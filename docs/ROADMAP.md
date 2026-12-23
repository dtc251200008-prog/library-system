# Lộ trình bài tập lớn: Hệ thống thư viện và đặt mượn sách phân tán

Phạm vi: HUONG-DAN-CHUNG phần 1 (yêu cầu kỹ thuật) và phần 2 (sản phẩm nộp). Bỏ qua phần 3 (mở rộng).

| GĐ | Nội dung | Thời gian | Số ngày |
|---|---|---|---|
| 1 | Phân tích và thiết kế | T2 21/12/2026 - T5 24/12/2026 | 4 |
| 2 | CSDL và API tra cứu sách | T6 25/12/2026 - T2 28/12/2026 | 4 |
| 3 | Gửi yêu cầu đặt mượn qua RabbitMQ | T3 29/12/2026 - T7 02/01/2027 | 5 |
| 4 | Reservation Worker | CN 03/01/2027 - T5 07/01/2027 | 5 |
| 5 | Vòng đời Borrowed và Returned | T6 08/01/2027 - T2 11/01/2027 | 4 |
| 6 | Giao diện web và kiểm thử chịu lỗi | T3 12/01/2027 - T6 15/01/2027 | 4 |
| 7 | Docker hóa toàn hệ thống | T7 16/01/2027 - T3 19/01/2027 | 4 |
| 8 | README, báo cáo và tổng duyệt | T4 20/01/2027 - CN 24/01/2027 | 5 |

## Giai đoạn 1: Phân tích và thiết kế (T2 21/12/2026 - T5 24/12/2026)

**Mục tiêu:** Hiểu đề, chốt kiến trúc, dựng repo GitHub và khung dự án.

**Việc cần làm:**
- [ ] Đọc kỹ HUONG-DAN-CHUNG.md và đề tài 20
- [ ] Cài .NET 10 SDK, Docker Desktop, Git; tạo repo trống trên GitHub
- [ ] Đọc docs/architecture.md, tự vẽ lại sơ đồ kiến trúc và máy trạng thái bằng lời của mình
- [ ] Chạy apply-phase 1, rồi push lên GitHub
- [ ] Viết nháp Chương 1-2 của báo cáo

**Báo cáo:** Chương 1-2 (giới thiệu, phân tích yêu cầu)

**Commit:** `chore: khởi tạo repo, tài liệu thiết kế và model dùng chung`

## Giai đoạn 2: CSDL và API tra cứu sách (T6 25/12/2026 - T2 28/12/2026)

**Mục tiêu:** PostgreSQL + EF Core, API tra cứu sách và số bản khả dụng.

**Việc cần làm:**
- [ ] Chạy docker compose -f docker-compose.infra.yml up -d
- [ ] Chạy apply-phase 2, rồi dotnet run --project src/Library.Api
- [ ] Test GET /books, /books/{id}, /books/{id}/availability bằng trình duyệt hoặc Postman
- [ ] Hiểu EF Core: DbContext, seed data, EnsureCreated
- [ ] Viết phần thiết kế CSDL trong báo cáo

**Báo cáo:** Chương 4 (thiết kế CSDL, API tra cứu)

**Commit:** `feat(api): PostgreSQL + EF Core, API tra cứu sách và số bản khả dụng`

## Giai đoạn 3: Gửi yêu cầu đặt mượn qua RabbitMQ (T3 29/12/2026 - T7 02/01/2027)

**Mục tiêu:** POST /reservations lưu Pending và đẩy vào RabbitMQ; tra cứu trạng thái.

**Việc cần làm:**
- [ ] Mở RabbitMQ UI (localhost:15672), tìm hiểu queue, exchange, message
- [ ] Chạy apply-phase 3, test POST /reservations, xem message nằm trong queue
- [ ] Hiểu durable queue và persistent message
- [ ] Test GET /reservations/{id} và GET /users/{id}/reservations
- [ ] Viết phần giao tiếp bất đồng bộ trong báo cáo

**Báo cáo:** Chương 5 (RabbitMQ, luồng bất đồng bộ), phần 1

**Commit:** `feat(api): POST /reservations đẩy yêu cầu vào RabbitMQ, tra cứu trạng thái`

## Giai đoạn 4: Reservation Worker (CN 03/01/2027 - T5 07/01/2027)

**Mục tiêu:** Worker nhận tin nhắn, kiểm tra số bản, chuyển Reserved/Rejected.

**Việc cần làm:**
- [ ] Chạy apply-phase 4, chạy API và Worker cùng lúc
- [ ] Quan sát log của cả hai service khi đặt mượn
- [ ] Test hết bản (sách 3 chỉ có 1 bản)
- [ ] Hiểu manual ack, nack + requeue, UPDATE có điều kiện trong transaction
- [ ] Vẽ sơ đồ tuần tự (sequence) cho báo cáo

**Báo cáo:** Chương 5 phần 2 (worker, ack, xử lý đồng thời)

**Commit:** `feat(worker): xử lý yêu cầu đặt mượn, kiểm tra số bản khả dụng (Reserved/Rejected)`

## Giai đoạn 5: Vòng đời Borrowed và Returned (T6 08/01/2027 - T2 11/01/2027)

**Mục tiêu:** Hoàn thiện đủ 5 trạng thái: Pending, Reserved, Rejected, Borrowed, Returned.

**Việc cần làm:**
- [ ] Chạy apply-phase 5
- [ ] Test borrow, return và các trường hợp sai trạng thái (409)
- [ ] Kiểm tra số bản khả dụng thay đổi đúng
- [ ] Cập nhật máy trạng thái trong báo cáo

**Báo cáo:** Chương 4 (máy trạng thái)

**Commit:** `feat(api): chuyển trạng thái Borrowed/Returned và cập nhật số bản`

## Giai đoạn 6: Giao diện web và kiểm thử chịu lỗi (T3 12/01/2027 - T6 15/01/2027)

**Mục tiêu:** Giao diện web đơn giản, đủ chức năng để test; kiểm thử đủ kịch bản, kể cả khi service tạm dừng.

**Việc cần làm:**
- [ ] Chạy apply-phase 6, dùng web: tìm sách, đặt mượn, xem trạng thái, nhận và trả sách
- [ ] Làm lần lượt các kịch bản trong docs/test-scenarios.md, chụp ảnh/lưu log
- [ ] Ghi lại kết quả vào bảng kiểm thử của báo cáo

**Báo cáo:** Chương 7 (kết quả thực hiện, kiểm thử)

**Commit:** `feat(web): giao diện web và kịch bản kiểm thử chịu lỗi`

## Giai đoạn 7: Docker hóa toàn hệ thống (T7 16/01/2027 - T3 19/01/2027)

**Mục tiêu:** Dockerfile cho từng service, docker-compose.yml chạy cả hệ thống.

**Việc cần làm:**
- [ ] Chạy apply-phase 7, tạo .env từ .env.example
- [ ] docker compose up --build và test lại toàn bộ kịch bản
- [ ] Thử docker compose stop library-worker / rabbitmq rồi start lại
- [ ] Thử docker compose up --scale library-worker=2
- [ ] Viết phần triển khai trong báo cáo

**Báo cáo:** Chương 6 (triển khai Docker, cấu hình, logging)

**Commit:** `build: Dockerfile cho từng service và docker-compose.yml`

## Giai đoạn 8: README, báo cáo và tổng duyệt (T4 20/01/2027 - CN 24/01/2027)

**Mục tiêu:** Hoàn thiện README, báo cáo, tập demo và chuẩn bị vấn đáp.

**Việc cần làm:**
- [ ] Chạy apply-phase 8, rà lại README
- [ ] Hoàn thiện quyển báo cáo (sơ đồ, ảnh, đánh giá)
- [ ] Test chạy từ máy sạch: clone repo, docker compose up --build
- [ ] Tập demo và trả lời các câu trong docs/final-checklist.md

**Báo cáo:** Chương 8-9 (đánh giá, tài liệu tham khảo) và rà soát toàn bộ

**Commit:** `docs: README hoàn chỉnh và checklist nộp bài`
