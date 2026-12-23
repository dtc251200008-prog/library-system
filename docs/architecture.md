# Kiến trúc hệ thống

```mermaid
flowchart LR
    C[Client\nWeb] -->|HTTP| A[Library API\nASP.NET Core Minimal API]
    A -->|publish| Q[(RabbitMQ\nreservation.requests)]
    Q -->|consume| W[Library Worker]
    A --> D[(PostgreSQL)]
    W --> D
```

## Công nghệ
| Thành phần | Lựa chọn |
|---|---|
| Ngôn ngữ / nền tảng | C#, .NET 10 |
| API | ASP.NET Core Minimal API |
| Message broker | RabbitMQ (RabbitMQ.Client 7.x) |
| CSDL | PostgreSQL 17 + EF Core |
| Client | Web HTML/JS (wwwroot của Library API) |
| Triển khai | Docker + docker-compose |

## Máy trạng thái của yêu cầu đặt mượn
```mermaid
stateDiagram-v2
    [*] --> Pending: POST /reservations
    Pending --> Reserved: Worker: còn bản khả dụng (trừ 1 bản)
    Pending --> Rejected: Worker: hết bản
    Reserved --> Borrowed: PUT /reservations/{id}/borrow
    Borrowed --> Returned: PUT /reservations/{id}/return (cộng lại 1 bản)
```

## API
| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | /books | Danh sách sách (có thể lọc `?q=`) |
| GET | /books/{id} | Chi tiết sách |
| GET | /books/{id}/availability | Số bản khả dụng |
| POST | /reservations | Gửi yêu cầu đặt mượn -> `202 Accepted`, trạng thái `Pending` |
| GET | /reservations/{id} | Trạng thái yêu cầu |
| GET | /users/{userId}/reservations | Sách đã đặt / đang mượn của người dùng |
| PUT | /reservations/{id}/borrow | Reserved -> Borrowed |
| PUT | /reservations/{id}/return | Borrowed -> Returned |

## Mô hình dữ liệu
- Books(Id, Title, Author, TotalCopies, AvailableCopies)
- Users(Id, FullName, Email)
- Reservations(Id, UserId, BookId, Status, Reason, CreatedAt, UpdatedAt)

## Quyết định thiết kế
- Queue `durable`, tin nhắn `persistent`, worker `manual ack` -> không mất yêu cầu khi worker/RabbitMQ dừng.
- Worker trừ số bản bằng một câu UPDATE có điều kiện `AvailableCopies > 0` trong transaction -> không bán vượt số bản khi nhiều worker chạy song song.
- Worker bỏ qua yêu cầu không còn ở trạng thái `Pending` -> xử lý lặp lại không gây sai dữ liệu.
- API/Worker tự kết nối lại RabbitMQ và PostgreSQL khi tạm mất kết nối.
