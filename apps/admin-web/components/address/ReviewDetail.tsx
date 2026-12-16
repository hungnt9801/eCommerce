"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Combobox } from "@ecommerce/ui/primitives/Combobox";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Skeleton } from "@ecommerce/ui/primitives/Skeleton";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import {
  type AddressCandidateDto,
  type AddressReviewDto,
  type KetQuaGoi,
  type ReviewWardDto,
  MA_TAI_LAI,
  MA_THIEU_SO_NHA,
  goiDiaChi,
  hienOSoNha,
  khoaLoi,
  khoaUngVien,
  laCapTinh,
  thanXacNhan,
  thieuSoNha,
  xacNhanDuoc,
} from "@/lib/address";
import { CandidateList } from "@/components/address/CandidateList";
import { OriginalAddress } from "@/components/address/OriginalAddress";

type Tai<T> = { loai: "dangTai" } | { loai: "loi"; thongDiep: string | null } | { loai: "ok"; ds: T[] };

/** Đọc một danh sách; phản hồi không phải mảng là lỗi, mảng rỗng là empty (`D-372`). */
async function taiDanhSach<T>(duongDan: string): Promise<Tai<T>> {
  const kq = await goiDiaChi<T[]>(duongDan);
  if (kq.ok) {
    return Array.isArray(kq.data) ? { loai: "ok", ds: kq.data } : { loai: "loi", thongDiep: null };
  }
  return { loai: "loi", thongDiep: kq.mang ? null : [kq.code, kq.message].filter(Boolean).join(" — ") };
}

/**
 * Chi tiết một ca xác nhận (SRS `addr-003` §10.1): địa chỉ gốc, ứng viên, ô xã (ứng viên cấp tỉnh), ô số nhà
 * (nguồn thô), Xác nhận / Từ chối.
 */
export function ReviewDetail({
  review,
  onDone,
  onStale,
}: {
  review: AddressReviewDto;
  /** Quyết định thành công. */
  onDone: (thongDiep: string) => void;
  /** Review không còn dùng được (`0103`/`0308`/`0312`). */
  onStale: (thongDiep: string) => void;
}) {
  const t = useTranslations("common.addressReview");
  const tc = useTranslations("common");
  const router = useRouter();
  const id = review.reviewLedgerId ?? "";
  const choDuyet = review.status === "Pending";

  const [ungVien, setUngVien] = useState<Tai<AddressCandidateDto>>({ loai: "dangTai" });
  const [khoaChon, setKhoaChon] = useState<string | null>(null);
  const [xa, setXa] = useState<Tai<ReviewWardDto>>({ loai: "dangTai" });
  const [xaDaChon, setXaDaChon] = useState<string | null>(null);
  const [soNha, setSoNha] = useState(review.streetLine ?? "");
  const [dangGui, setDangGui] = useState<"confirm" | "reject" | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [moTuChoi, setMoTuChoi] = useState(false);
  const [lyDo, setLyDo] = useState("");
  const sending = useRef(false);

  const taiUngVien = useCallback(async () => {
    setUngVien({ loai: "dangTai" });
    setUngVien(await taiDanhSach<AddressCandidateDto>(`candidates?reviewLedgerId=${encodeURIComponent(id)}`));
  }, [id]);

  useEffect(() => {
    void taiUngVien();
  }, [taiUngVien]);

  const chon = ungVien.loai === "ok" ? (ungVien.ds.find((u) => khoaUngVien(u) === khoaChon) ?? null) : null;
  const maTinh = chon && laCapTinh(chon) ? (chon.provinceCode ?? null) : null;
  const luaChon = { ungVien: chon, xaDaChon, soNha };

  const taiXa = useCallback(async (provinceCode: string) => {
    setXa({ loai: "dangTai" });
    return taiDanhSach<ReviewWardDto>(`review-wards?provinceCode=${encodeURIComponent(provinceCode)}`);
  }, []);

  useEffect(() => {
    if (!maTinh) return;
    let boQua = false;
    void taiXa(maTinh).then((kq) => {
      if (!boQua) setXa(kq);
    });
    return () => {
      boQua = true;
    };
  }, [maTinh, taiXa]);

  function chonUngVien(khoa: string) {
    setKhoaChon(khoa);
    setXaDaChon(null);
    setLoi(null);
  }

  function xuLyLoi(kq: Extract<KetQuaGoi<unknown>, { ok: false }>) {
    if (kq.mang) {
      setLoi(t("network"));
      return;
    }

    const khoa = khoaLoi(kq.code);
    const thongDiep = khoa ? `${t(khoa)} (${kq.code})` : [kq.code, kq.message].filter(Boolean).join(" — ");

    if (kq.code && MA_TAI_LAI.includes(kq.code)) {
      setMoTuChoi(false);
      onStale(thongDiep);
      return;
    }

    setLoi(thongDiep);
    // Trạng thái địa chỉ nguồn có thể đã đổi giữa lúc đọc và lúc xác nhận ⇒ đọc lại, giữ nguyên màn.
    if (kq.code === MA_THIEU_SO_NHA) router.refresh();
  }

  async function gui(loai: "confirm" | "reject", than: unknown, thanhCong: string) {
    if (sending.current) return;
    sending.current = true;
    setDangGui(loai);
    setLoi(null);

    const kq = await goiDiaChi<AddressReviewDto>(loai, than);

    sending.current = false;
    setDangGui(null);

    if (kq.ok) {
      setMoTuChoi(false);
      onDone(thanhCong);
      return;
    }
    xuLyLoi(kq);
  }

  function dongTuChoi(open: boolean) {
    if (!open && sending.current) return;
    setMoTuChoi(open);
    if (!open) setLoi(null);
  }

  const coUngVien = ungVien.loai === "ok" && ungVien.ds.length > 0;

  return (
    <Card as="section" className="space-y-3" data-testid="address-review-detail">
      <div className="grid gap-3 lg:grid-cols-2">
        <OriginalAddress review={review} />

        <section className="space-y-2">
          <h2 className="text-[13px] font-semibold">{t("candidates.title")}</h2>

          {ungVien.loai === "dangTai" ? (
            <div role="status" aria-label={tc("loading")} className="space-y-2">
              <Skeleton className="h-10 w-full" />
              <Skeleton className="h-10 w-full" />
            </div>
          ) : ungVien.loai === "loi" ? (
            <Alert
              tone="danger"
              actions={
                <Button type="button" variant="secondary" onClick={() => void taiUngVien()}>
                  {tc("retry")}
                </Button>
              }
            >
              {ungVien.thongDiep ?? t("candidates.loadError")}
            </Alert>
          ) : (
            <CandidateList
              candidates={ungVien.ds}
              selectedKey={khoaChon}
              onSelect={chonUngVien}
              readOnly={!choDuyet || dangGui !== null}
            />
          )}

          {choDuyet && maTinh ? (
            xa.loai === "loi" ? (
              <Alert
                tone="danger"
                actions={
                  <Button type="button" variant="secondary" onClick={() => void taiXa(maTinh).then(setXa)}>
                    {tc("retry")}
                  </Button>
                }
              >
                {xa.thongDiep ?? t("ward.loadError")}
              </Alert>
            ) : xa.loai === "ok" && xa.ds.length === 0 ? (
              <Alert tone="warning">{t("ward.empty")}</Alert>
            ) : (
              <div className="space-y-1">
                <div className="text-[12px] font-medium">{t("ward.label")}</div>
                <Combobox
                  ariaLabel={t("ward.label")}
                  placeholder={t("ward.placeholder")}
                  searchPlaceholder={t("ward.search")}
                  labels={{ empty: t("ward.noMatch"), clear: t("ward.clear"), loading: tc("loading") }}
                  loading={xa.loai === "dangTai"}
                  disabled={dangGui !== null}
                  items={
                    xa.loai === "ok"
                      ? xa.ds.map((w) => ({
                          value: w.code ?? "",
                          label: `${w.name ?? ""} (${w.code ?? ""})`,
                          keywords: [w.name ?? "", w.code ?? ""],
                        }))
                      : []
                  }
                  value={xaDaChon}
                  onValueChange={(value) => setXaDaChon(typeof value === "string" ? value : null)}
                />
              </div>
            )
          ) : null}
        </section>
      </div>

      {choDuyet ? (
        <>
          {hienOSoNha(review) ? (
            <FormField
              label={t("street.label")}
              htmlFor="review-street"
              required={review.canNhapSoNhaDuong === true}
              hint={review.canNhapSoNhaDuong ? t("street.requiredHint") : t("street.hint")}
            >
              <Input
                id="review-street"
                data-testid="review-street"
                value={soNha}
                disabled={dangGui !== null}
                invalid={thieuSoNha(review, soNha)}
                onChange={(event) => setSoNha(event.target.value)}
              />
            </FormField>
          ) : null}

          {loi && !moTuChoi ? <Alert tone="danger">{loi}</Alert> : null}

          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              variant="primary"
              disabled={!xacNhanDuoc(review, luaChon) || dangGui !== null || !coUngVien}
              loading={dangGui === "confirm"}
              labels={{ loading: t("confirming") }}
              onClick={() => void gui("confirm", thanXacNhan(review, luaChon), t("confirmed"))}
            >
              {t("confirm")}
            </Button>
            <Button
              type="button"
              variant="secondary"
              disabled={dangGui !== null}
              onClick={() => {
                setLoi(null);
                setMoTuChoi(true);
              }}
            >
              {t("reject.open")}
            </Button>
          </div>

          <Dialog
            open={moTuChoi}
            onOpenChange={dongTuChoi}
            title={t("reject.title")}
            description={t("reject.description")}
            labels={{ close: t("reject.close") }}
            footer={
              <>
                <Button type="button" variant="secondary" disabled={dangGui !== null} onClick={() => dongTuChoi(false)}>
                  {t("reject.cancel")}
                </Button>
                <Button
                  type="button"
                  variant="danger"
                  disabled={!lyDo.trim() || dangGui !== null}
                  loading={dangGui === "reject"}
                  labels={{ loading: t("reject.submitting") }}
                  onClick={() => void gui("reject", { reviewLedgerId: id, reason: lyDo.trim() }, t("reject.done"))}
                >
                  {t("reject.submit")}
                </Button>
              </>
            }
          >
            <FormField label={t("reject.reason")} htmlFor="review-reject-reason" required>
              <Textarea
                id="review-reject-reason"
                maxLength={2048}
                rows={4}
                value={lyDo}
                onChange={(event) => setLyDo(event.target.value)}
              />
            </FormField>
            {loi ? <Alert tone="danger">{loi}</Alert> : null}
          </Dialog>
        </>
      ) : null}
    </Card>
  );
}
