"use client";

import { useMemo, useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import {
  type PromotionConditionGroupType,
  type PromotionDetailDto,
  type PromotionDto,
  type PromotionRuleCatalogItemDto,
  type PromotionStatus,
  type PromotionTreeNodeInput,
  type PromotionTreeValidationResultDto,
  NHAN_COD_CAN_XAC_THUC,
  canhBaoChiPhiSeed,
  dongHoGioiHan,
  laDichSetStatusHopLe,
  moTaLoiPromotion,
  mucCanhBao,
  nhanNhom,
  nhanRule,
  nhanTrangThai,
  thieuNhanRule,
} from "@/lib/promotion";

/**
 * **DỰNG CÂY ĐIỀU KIỆN + DUYỆT + ĐỔI TRẠNG THÁI** — `PRO-002`.
 *
 * 🚨 Đồng hồ giới hạn (`D-288`): trần lấy **duy nhất** từ `promotion.limits`;
 * không fallback hằng số. `0001`/`0002` ⇒ tải lại chi tiết để cập nhật `limits`.
 *
 * 🔒 D5/D6 + `D-371` Q2: giữ **nguyên** logic đệ quy (`themNhom`/`themLa`/
 * `xoaNode`/`doiNhom`/`doiRule`/`luuCay`/`duyet`/`doiTrangThai`); chỉ đổi lớp
 * trình bày (Card/Button/Select/Badge/Alert/EmptyState). KHÔNG dùng `TreeView`.
 */
export function TreeBuilder({
  promotion,
  catalog,
  coQuyenManage,
  coQuyenDuyet,
}: {
  business: string;
  promotion: PromotionDetailDto;
  catalog: PromotionRuleCatalogItemDto[];
  coQuyenManage: boolean;
  coQuyenDuyet: boolean;
}) {
  const t = useTranslations("common.promotions.tree");
  const te = useTranslations("common.promotions.enums");
  const router = useRouter();
  const id = promotion.id ?? "";

  const [status, setStatus] = useState<PromotionStatus>((promotion.status ?? 0) as PromotionStatus);
  const [limits, setLimits] = useState(promotion.limits ?? {});
  const [nodes, setNodes] = useState<PromotionTreeNodeInput[]>(() =>
    (promotion.nodes ?? []).map(tuDto),
  );
  const [serverSoDo, setServerSoDo] = useState<PromotionTreeValidationResultDto | null>(null);

  const [dangLuu, setDangLuu] = useState(false);
  const [dangDuyet, setDangDuyet] = useState(false);
  const [dangDoiTrangThai, setDangDoiTrangThai] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);
  const [thongBao, setThongBao] = useState<string | null>(null);

  // ── Số đếm + đồng hồ giới hạn ──────────────────────────────────────────
  const dongHo = useMemo(() => dongHoGioiHan(limits, nodes, catalog), [limits, nodes, catalog]);
  const goc = useMemo(() => nodes.filter((n) => (n.parentId ?? null) === null), [nodes]);
  const dung1Goc = goc.length === 1;

  // 📌 Số chính thức của server chỉ thay số client **sau** khi lưu thành công.
  const hienThi = serverSoDo
    ? {
        nodeCount: serverSoDo.nodeCount ?? 0,
        depth: serverSoDo.depth ?? 0,
        leafCount: serverSoDo.leafCount ?? 0,
        declaredCost: serverSoDo.declaredCost ?? 0,
      }
    : dongHo.soDo;

  const lyDoKhoa = useMemo<string | null>(() => {
    if (status !== 0) return t("reasonDraftOnly");
    if (!coQuyenManage) return t("reasonNoManage");
    if (nodes.length === 0) return t("reasonNoNodes");
    if (!dung1Goc) return t("reasonNotOneRoot");
    if (dongHo.khoa) return dongHo.lyDo;
    return null;
  }, [status, coQuyenManage, nodes.length, dung1Goc, dongHo, t]);

  const coTheLuu = lyDoKhoa === null && !dangLuu;

  // ── Sửa cây (xoá serverSoDo ⇒ quay lại số client) ─────────────────────
  function suaCay(fn: (cu: PromotionTreeNodeInput[]) => PromotionTreeNodeInput[]) {
    setNodes((cu) => fn(cu));
    setServerSoDo(null);
    setThongBao(null);
    setLoi(null);
  }

  function themNhom(parentId: string | null) {
    suaCay((cu) => [
      ...cu,
      {
        id: uuid(),
        parentId,
        isGroup: true,
        interactionType: 0 as PromotionConditionGroupType,
        ruleSystemName: null,
        configJson: null,
        sortOrder: demCon(cu, parentId),
      },
    ]);
  }

  function themLa(parentId: string | null) {
    const macDinh = catalog[0]?.systemName ?? null;
    suaCay((cu) => [
      ...cu,
      {
        id: uuid(),
        parentId,
        isGroup: false,
        interactionType: undefined,
        ruleSystemName: macDinh,
        configJson: null,
        sortOrder: demCon(cu, parentId),
      },
    ]);
  }

  function xoaNode(nodeId: string) {
    suaCay((cu) => {
      const xoa = new Set<string>([nodeId]);
      let thayDoi = true;
      while (thayDoi) {
        thayDoi = false;
        for (const n of cu) {
          if (n.parentId && xoa.has(n.parentId) && n.id && !xoa.has(n.id)) {
            xoa.add(n.id);
            thayDoi = true;
          }
        }
      }
      return cu.filter((n) => !n.id || !xoa.has(n.id));
    });
  }

  function doiNhom(nodeId: string, kieu: PromotionConditionGroupType) {
    suaCay((cu) => cu.map((n) => (n.id === nodeId ? { ...n, interactionType: kieu } : n)));
  }

  function doiRule(nodeId: string, systemName: string) {
    suaCay((cu) => cu.map((n) => (n.id === nodeId ? { ...n, ruleSystemName: systemName } : n)));
  }

  // ── Gọi API ────────────────────────────────────────────────────────────
  async function taiLaiLimits() {
    try {
      const res = await fetch(`/api/proxy/v1/promotion/${encodeURIComponent(id)}`);
      if (res.ok) {
        const d = (await res.json()) as PromotionDetailDto;
        if (d.limits) setLimits(d.limits);
      }
    } catch {
      /* bỏ qua — đã có thông báo lỗi chính */
    }
  }

  async function luuCay() {
    if (dangLuu || lyDoKhoa !== null) return;
    setDangLuu(true);
    setLoi(null);
    setThongBao(null);

    const payload = {
      nodes: nodes.map((n) => ({
        id: n.id,
        parentId: n.parentId ?? null,
        isGroup: !!n.isGroup,
        interactionType: n.isGroup ? (n.interactionType ?? 0) : undefined,
        ruleSystemName: n.isGroup ? null : n.ruleSystemName ?? null,
        configJson: null, // 4 rule v1 không có tham số — D-287
        sortOrder: n.sortOrder ?? 0,
      })),
    };

    try {
      const res = await fetch(`/api/proxy/v1/promotion/${encodeURIComponent(id)}/save-tree`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        if (
          failure.code === "eCommerce:Promotion:0001" ||
          failure.code === "eCommerce:Promotion:0002"
        ) {
          await taiLaiLimits();
        }
        setLoi(moTaLoiPromotion(failure.code) ?? failure.message);
        return;
      }

      const kq = (await res.json()) as PromotionTreeValidationResultDto;
      setServerSoDo(kq);
      setThongBao(
        t("savedOk", {
          nodeCount: kq.nodeCount ?? 0,
          depth: kq.depth ?? 0,
          leafCount: kq.leafCount ?? 0,
          declaredCost: kq.declaredCost ?? 0,
        }),
      );
    } catch {
      setLoi(t("network"));
    } finally {
      setDangLuu(false);
    }
  }

  async function duyet() {
    if (dangDuyet) return;
    setDangDuyet(true);
    setLoi(null);
    setThongBao(null);
    try {
      const res = await fetch(`/api/proxy/v1/promotion/${encodeURIComponent(id)}/approve`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
      });
      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(moTaLoiPromotion(failure.code) ?? failure.message);
        return;
      }
      const p = (await res.json()) as PromotionDto;
      if (p.status != null) setStatus(p.status);
      setThongBao(t("approvedOk"));
      router.refresh();
    } catch {
      setLoi(t("network"));
    } finally {
      setDangDuyet(false);
    }
  }

  async function doiTrangThai(dich: PromotionStatus) {
    if (dangDoiTrangThai) return;
    if (!laDichSetStatusHopLe(dich)) {
      setLoi(t("invalidStatusTarget"));
      return;
    }
    setDangDoiTrangThai(true);
    setLoi(null);
    setThongBao(null);
    try {
      const res = await fetch(`/api/proxy/v1/promotion/${encodeURIComponent(id)}/set-status`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ status: dich }),
      });
      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoi(moTaLoiPromotion(failure.code) ?? failure.message);
        return;
      }
      const p = (await res.json()) as PromotionDto;
      if (p.status != null) setStatus(p.status);
      setThongBao(t("statusChanged", { status: nhanTrangThai(p.status, te) }));
      router.refresh();
    } catch {
      setLoi(t("network"));
    } finally {
      setDangDoiTrangThai(false);
    }
  }

  // ── Cảnh báo seed/COD theo rule đang dùng ──────────────────────────────
  const ruleDangDung = useMemo(
    () =>
      Array.from(new Set(nodes.filter((n) => !n.isGroup).map((n) => n.ruleSystemName ?? ""))).filter(
        (x) => x !== "",
      ),
    [nodes],
  );
  const canhBaoSeed = ruleDangDung
    .map((ten) => catalog.find((r) => (r.systemName ?? "") === ten))
    .map((r) => (r ? canhBaoChiPhiSeed(r) : null))
    .filter((x): x is string => x !== null);
  const coCod = ruleDangDung.some(
    (ten) => catalog.find((r) => (r.systemName ?? "") === ten)?.requiresVerifiedCod === true,
  );

  // ── Duyệt cây ──────────────────────────────────────────────────────────
  const conCua = useMemo(() => {
    const m = new Map<string, PromotionTreeNodeInput[]>();
    for (const n of nodes) {
      const k = n.parentId ?? "";
      if (!m.has(k)) m.set(k, []);
      m.get(k)!.push(n);
    }
    return m;
  }, [nodes]);

  function renderNode(node: PromotionTreeNodeInput, level: number): ReactNode {
    const con = conCua.get(node.id ?? "") ?? [];
    const pad = { paddingLeft: level * 18 } as const;

    if (node.isGroup) {
      const kieu = (node.interactionType ?? 0) as PromotionConditionGroupType;
      return (
        <div
          key={node.id}
          role="group"
          aria-label={`${t("conditions")} ${nhanNhom(kieu, te)}`}
          className="border rounded p-2 my-1"
          style={{ ...pad, borderColor: "var(--border)" }}
        >
          <div className="flex flex-wrap items-center gap-2">
            <Badge tone={kieu === 1 ? "primary" : "success"}>
              {t("groupLabel", { kind: nhanNhom(kieu, te) })}
            </Badge>
            <div className="flex items-center gap-1">
              <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
                {t("groupKind")}
              </span>
              <Select
                value={String(kieu)}
                disabled={!coQuyenManage || status !== 0}
                onValueChange={(value) =>
                  doiNhom(node.id ?? "", Number(value) as PromotionConditionGroupType)
                }
              >
                <SelectTrigger className="w-[90px]" aria-label={t("groupKind")}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="0">AND</SelectItem>
                  <SelectItem value="1">OR</SelectItem>
                </SelectContent>
              </Select>
            </div>
            {coQuyenManage && status === 0 ? (
              <div className="ml-auto flex items-center gap-1">
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  onClick={() => themNhom(node.id ?? null)}
                >
                  {t("addGroup")}
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  onClick={() => themLa(node.id ?? null)}
                >
                  {t("addLeaf")}
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  style={{ color: "var(--danger-on-soft)" }}
                  onClick={() => xoaNode(node.id ?? "")}
                >
                  {t("deleteNode")}
                </Button>
              </div>
            ) : null}
          </div>

          {con.length === 0 ? (
            <p className="text-[11px] mt-1" style={{ color: "var(--text-muted-strong)" }}>
              {t("emptyGroup")}
            </p>
          ) : (
            <div className="mt-1">{con.map((c) => renderNode(c, level + 1))}</div>
          )}
        </div>
      );
    }

    const rule = catalog.find((r) => (r.systemName ?? "") === (node.ruleSystemName ?? ""));
    const thongTin = rule ?? { systemName: node.ruleSystemName ?? "", label: node.ruleSystemName ?? "" };
    const thieuNhan = thieuNhanRule(thongTin);
    const seed = rule ? canhBaoChiPhiSeed(rule) : null;
    const cod = rule?.requiresVerifiedCod === true;

    return (
      <div
        key={node.id}
        className="flex flex-wrap items-center gap-2 border rounded p-2 my-1"
        style={{ ...pad, borderColor: "var(--border)" }}
      >
        <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("condition")}:
        </span>
        <Select
          value={node.ruleSystemName ?? ""}
          disabled={!coQuyenManage || status !== 0}
          onValueChange={(value) => doiRule(node.id ?? "", value)}
        >
          <SelectTrigger className="min-w-[240px]" aria-label={t("condition")}>
            <SelectValue placeholder="—" />
          </SelectTrigger>
          <SelectContent>
            {!rule ? (
              <SelectItem value={node.ruleSystemName ?? ""}>{node.ruleSystemName ?? "—"}</SelectItem>
            ) : null}
            {catalog.map((r) => (
              <SelectItem key={r.systemName ?? ""} value={r.systemName ?? ""}>
                {nhanRule(r)}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>

        {thieuNhan ? <Badge tone="warning">{t("missingLabel")}</Badge> : null}
        {cod ? <span className="text-[11px]" style={{ color: "var(--warning-on-soft)" }}>{NHAN_COD_CAN_XAC_THUC}</span> : null}

        {coQuyenManage && status === 0 ? (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            className="ml-auto"
            style={{ color: "var(--danger-on-soft)" }}
            onClick={() => xoaNode(node.id ?? "")}
          >
            {t("deleteNode")}
          </Button>
        ) : null}

        {seed ? (
          <div className="basis-full text-[11px]" style={{ color: "var(--warning-on-soft)" }}>
            {seed}
          </div>
        ) : null}
      </div>
    );
  }

  const gocNodes = conCua.get("") ?? [];

  const nutTrangThai: Array<{ nhan: string; dich: PromotionStatus; nguyHiem?: boolean }> = (() => {
    if (status === 0) return [{ nhan: t("cancel"), dich: 5 as PromotionStatus, nguyHiem: true }];
    if (status === 1)
      return [
        { nhan: t("activate"), dich: 2 as PromotionStatus },
        { nhan: t("cancel"), dich: 5 as PromotionStatus, nguyHiem: true },
      ];
    if (status === 2)
      return [
        { nhan: t("pause"), dich: 3 as PromotionStatus },
        { nhan: t("cancel"), dich: 5 as PromotionStatus, nguyHiem: true },
      ];
    if (status === 3)
      return [
        { nhan: t("resume"), dich: 2 as PromotionStatus },
        { nhan: t("cancel"), dich: 5 as PromotionStatus, nguyHiem: true },
      ];
    return [];
  })();

  return (
    <div className="space-y-3" data-testid="promo-tree">
      {/* Trạng thái + nút duyệt / đổi trạng thái */}
      <Card as="section" className="space-y-2">
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-[13px] font-semibold">
            {promotion.code} — {promotion.name}
          </span>
          <Badge tone={status === 1 || status === 2 ? "success" : status === 0 ? "warning" : "neutral"}>
            {t("status")}: <b>{nhanTrangThai(status, te)}</b>
          </Badge>

          <div className="ml-auto flex items-center gap-2">
            {coQuyenDuyet && status === 0 ? (
              <Button
                type="button"
                variant="primary"
                onClick={() => void duyet()}
                disabled={dangDuyet || dangLuu}
                loading={dangDuyet}
                labels={{ loading: t("approving") }}
                title={t("approveTitle")}
              >
                {t("approve")}
              </Button>
            ) : null}
            {coQuyenManage
              ? nutTrangThai.map((b) => (
                  <Button
                    key={b.nhan}
                    type="button"
                    variant={b.nguyHiem ? "danger" : "secondary"}
                    onClick={() => void doiTrangThai(b.dich)}
                    disabled={dangDoiTrangThai || dangLuu}
                  >
                    {b.nhan}
                  </Button>
                ))
              : null}
          </div>
        </div>

        {status !== 0 ? (
          <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("draftOnlyNote")}
          </p>
        ) : null}
        {!coQuyenDuyet ? (
          <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("approveDenied")}
          </p>
        ) : null}

        {loi ? <Alert tone="danger">{loi}</Alert> : null}
        {thongBao ? <Alert tone="success">{thongBao}</Alert> : null}
      </Card>

      {/* Đồng hồ giới hạn — trần DUY NHẤT từ promotion.limits */}
      <Card as="section" className="space-y-2">
        <div className="flex items-center gap-2">
          <span className="text-[13px] font-semibold">{t("limits")}</span>
          {serverSoDo ? (
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("limitsOfficialNote")}
            </span>
          ) : null}
        </div>
        <div className="grid grid-cols-2 md:grid-cols-4 gap-2">
          {[
            { nhan: t("nodes"), dung: hienThi.nodeCount, tran: limits.maxNodes ?? 0 },
            { nhan: t("depth"), dung: hienThi.depth, tran: limits.maxDepth ?? 0 },
            { nhan: t("leaves"), dung: hienThi.leafCount, tran: limits.maxLeaves ?? 0 },
            {
              nhan: t("combinations"),
              dung: hienThi.declaredCost,
              tran: limits.maxDeclaredCombinations ?? 0,
            },
          ].map((m) => {
            const muc = mucCanhBao(m.dung, m.tran);
            const mau =
              muc === "do"
                ? "var(--danger-on-soft)"
                : muc === "vang"
                  ? "var(--warning-on-soft)"
                  : "var(--text)";
            return (
              <div key={m.nhan} className="rounded p-2" style={{ background: "var(--surface-alt)" }}>
                <div className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
                  {m.nhan}
                </div>
                <div className="text-[15px] font-semibold tabular" style={{ color: mau }}>
                  {m.dung}{" "}
                  <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
                    / {m.tran}
                  </span>
                </div>
              </div>
            );
          })}
        </div>
        {dongHo.canhBaoToHop !== "binh-thuong" ? (
          <Alert tone="warning">{t("limitsWarning")}</Alert>
        ) : null}
      </Card>

      {/* Cảnh báo seed / COD */}
      {canhBaoSeed.length > 0 || coCod ? (
        <Alert tone="warning">
          {coCod ? <div>{NHAN_COD_CAN_XAC_THUC}</div> : null}
          {canhBaoSeed.map((c) => (
            <div key={c}>{c}</div>
          ))}
          <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("costsNote")}
          </p>
        </Alert>
      ) : null}

      {/* Cây điều kiện */}
      <Card as="section" className="space-y-2">
        <div className="flex items-center gap-2">
          <span className="text-[13px] font-semibold">{t("conditions")}</span>
          {coQuyenManage && status === 0 && nodes.length === 0 ? (
            <div className="ml-auto">
              <Button type="button" variant="primary" onClick={() => themNhom(null)}>
                {t("addRoot")}
              </Button>
            </div>
          ) : null}
        </div>

        {nodes.length === 0 ? (
          <EmptyState
            title={t("empty")}
            action={
              coQuyenManage && status === 0 ? (
                <Button type="button" variant="primary" onClick={() => themNhom(null)}>
                  {t("addRoot")}
                </Button>
              ) : undefined
            }
          />
        ) : (
          <div>{gocNodes.map((n) => renderNode(n, 0))}</div>
        )}

        {ruleDangDung.length > 0 ? (
          <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("ruleNote")}
          </p>
        ) : null}
      </Card>

      {/* Lưu cây */}
      <Card as="section">
        <div className="flex flex-wrap items-center gap-2">
          <Button
            type="button"
            variant="primary"
            onClick={() => void luuCay()}
            disabled={!coTheLuu}
            loading={dangLuu}
            labels={{ loading: t("saving") }}
            title={lyDoKhoa ?? t("saveTitle")}
          >
            {t("save")}
          </Button>
          {lyDoKhoa ? (
            <span className="text-[12px]" style={{ color: "var(--danger-on-soft)" }}>
              {t("cannotSave", { reason: lyDoKhoa })}
            </span>
          ) : null}
          <span className="ml-auto text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {serverSoDo ? t("official") : t("estimated")}
          </span>
        </div>
      </Card>
    </div>
  );
}

function tuDto(n: NonNullable<PromotionDetailDto["nodes"]>[number]): PromotionTreeNodeInput {
  return {
    id: n.id,
    parentId: n.parentId ?? null,
    isGroup: n.isGroup,
    interactionType: n.isGroup ? n.interactionType ?? (0 as PromotionConditionGroupType) : undefined,
    ruleSystemName: n.isGroup ? null : n.ruleSystemName ?? null,
    configJson: null,
    sortOrder: n.sortOrder ?? 0,
  };
}

function demCon(cu: PromotionTreeNodeInput[], parentId: string | null): number {
  return cu.filter((n) => (n.parentId ?? null) === parentId).length;
}

function uuid(): string {
  const c = globalThis.crypto;
  if (c && typeof c.randomUUID === "function") return c.randomUUID();
  return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, (ch) => {
    const r = (Math.random() * 16) | 0;
    const v = ch === "x" ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}
