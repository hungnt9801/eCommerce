/**
 * Dòng **"Mã tra cứu: {id}"** ở khối lỗi màn vận chuyển (`D-531` Q28, `XC-005` BR-XC-005-001) — để người dùng đọc cho
 * nhân viên kỹ thuật tra log. Chỉ hiện khi có giá trị (không bao giờ dòng rỗng). Không hook ⇒ dùng được ở server lẫn client.
 */
export function MaTraCuu({ label, testId }: { label: string | null; testId: string }) {
  if (!label) return null;
  return (
    <div className="tabular text-[11px]" data-testid={testId}>
      {label}
    </div>
  );
}
