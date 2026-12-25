# Vidhai Farms

Angular storefront and ASP.NET Core 10 API for turmeric products and enquiries.

## Requirements

- .NET 10 SDK
- Node.js 20.19+ and npm
- Docker Desktop for Mac (Apple Silicon)

SQL Server's Linux image runs as `linux/amd64` on Apple Silicon. Docker Desktop may use emulation, so enable its x86/amd64 emulation support.

## Run

1. Start SQL Server from this directory:

   ```sh
   docker compose up -d
   ```

2. In another terminal, start the API:

   ```sh
   cd api
   dotnet run
   ```

   The API listens at `http://localhost:5050`. The database is created on startup.
   The development admin login is `admin@vidhaifarms.com` / `ChangeMe123!`.
   Change `Admin:Password` and `Jwt:Key` in `api/appsettings.json` before use
   outside local development.

3. Configure `Email` in `api/appsettings.json` with an SMTP host, port, username,
   password, sender address, and admin recipient. Enquiries are stored before
   email delivery is attempted. If SMTP delivery fails, the API reports an error
   and the saved enquiry remains available to the admin.

4. In another terminal, start Angular:

   ```sh
   cd client
   npm install
   npm start
   ```

   Open `http://localhost:4200`.

The API's default database connection targets SQL Server on `localhost:1433`.
Override settings with environment variables for deployments (for example
`ConnectionStrings__Default`, `Admin__Password`, and `Jwt__Key`).
