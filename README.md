# UTS IF133 – Inventory Product API (`UTS_IF133_1003260056`)

---

## How to Run 

### Restore, Build, & Migration Database SQLite

Masuk ke folder project lalu jalankan:

```bash
cd UTS_IF133_1003260056
dotnet restore
dotnet build
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Setelah `dotnet ef database update` selesai, file database `inventory.db` akan otomatis dibuat di folder project.
OR Using dockerfile

```
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["UTS_IF133_1003260056.csproj", "./"]
RUN dotnet restore "UTS_IF133_1003260056.csproj"

COPY . .
RUN dotnet publish "UTS_IF133_1003260056.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Development

EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "UTS_IF133_1003260056.dll"]

```
### 3. Jalankan Aplikasi

```
dotnet run

OR 

docker run --rm -p 5133:8080 -v "$(pwd)/data:/app/data" {your_image}
```

Server akan berjalan di `http://localhost:5133`.  

Swagger
```text
http://localhost:5133/swagger
```

## Endpoint & Skenario Pengujian (Swagger)

| Method | Endpoint | Deskripsi | Status Code |
|---|---|---|---|
| `GET` | `/api/products` | Ambil semua produk | `200 OK` |
| `GET` | `/api/products/{id}` | Ambil produk berdasarkan ID | `200 OK` / `404 Not Found` |
| `POST` | `/api/products` | Tambah produk baru | `201 Created` / `400 Bad Request` / `409 Conflict` |
| `PUT` | `/api/products/{id}` | Update data produk | `204 No Content` / `400 Bad Request` / `404 Not Found` / `409 Conflict` |
| `DELETE` | `/api/products/{id}` | Hapus produk | `204 No Content` / `404 Not Found` |

Contoh payload valid untuk `POST /api/products`:

```json
{
  "code": "PRD-001",
  "name": "Keyboard Mechanical",
  "price": 750000,
  "stock": 12,
  "isActive": true
}
```

