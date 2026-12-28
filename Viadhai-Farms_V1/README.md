# Viadhai Farms

Angular and ASP.NET Core website for Viadhai Farms. The application includes
ASP.NET Core Identity, SQL Server persistence, role-based authentication,
product and About Us management, customer product enquiries, and Admin customer
and enquiry management.

## Stack

- Angular 22
- ASP.NET Core Web API on .NET 10
- Entity Framework Core with SQL Server
- ASP.NET Core Identity and JWT roles (`Admin`, `Customer`)

## Database

The initial migration creates the standard Identity tables
(`AspNetUsers`, `AspNetRoles`, user/role claims, logins, tokens, and role
memberships) plus:

- `CustomerProfiles`, one-to-one with `AspNetUsers`
- `Products`, with `IsDeleted` soft-delete filtering
- `ProductImages`, retained when a product is soft-deleted
- `Enquiries`, with customer/product foreign keys and buyer-detail snapshots
- `AboutContent`, with unique section keys and an updating-user foreign key

Enquiries restrict physical deletion of referenced users and products. Product
soft delete is applied by the EF Core context and normal product queries exclude
deleted rows.
Customer profiles store the customer's marketing consent decision and its UTC
capture time.
Products include turmeric type, price, currency, unit, short description,
specification, and uses. The API seeds sample Erode Special, Salem Turmeric,
and Lakadong Turmeric records at INR 100/kg when absent.

On startup, the API applies EF migrations, seeds the `Admin` and `Customer`
roles, and creates the configured first Admin if absent. It does not reset an
existing Admin password. Public registration always assigns the `Customer`
role. Customer registration records the marketing consent answer and the UTC
time when the choice was submitted. Admin account creation is restricted to an
authenticated Admin. Login and registration requests are rate-limited per
client IP (10 login attempts per minute; 5 registrations per 15 minutes).

## Local setup

Prerequisites: .NET 10 SDK, Node.js 26 LTS, npm, and SQL Server or Docker.

1. Copy `.env.example` to `.env`, replace the placeholder with a strong local
   SQL Server password, then start SQL Server:

   ```sh
   docker compose up -d
   ```

2. Configure API settings through .NET user-secrets (or environment variables).
   Never commit the actual values:

   ```sh
   dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=ViadhaiFarms;User Id=sa;Password=YOUR_LOCAL_DB_PASSWORD;Encrypt=True;TrustServerCertificate=True" --project api
   dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_RANDOM_SECRET_OF_AT_LEAST_32_BYTES" --project api
   dotnet user-secrets set "Jwt:Issuer" "ViadhaiFarms" --project api
   dotnet user-secrets set "Jwt:Audience" "ViadhaiFarms.Web" --project api
   dotnet user-secrets set "Jwt:LifetimeMinutes" "60" --project api
   dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com" --project api
   dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE_WITH_A_STRONG_ADMIN_PASSWORD" --project api
   dotnet user-secrets set "BootstrapAdmin:FullName" "Viadhai Farms Admin" --project api
   dotnet user-secrets set "Smtp:Host" "YOUR_SMTP_HOST" --project api
   dotnet user-secrets set "Smtp:Port" "587" --project api
   dotnet user-secrets set "Smtp:UserName" "YOUR_SMTP_USERNAME" --project api
   dotnet user-secrets set "Smtp:Password" "YOUR_SMTP_PASSWORD" --project api
   dotnet user-secrets set "Smtp:FromAddress" "YOUR_VERIFIED_SENDER_ADDRESS" --project api
   dotnet user-secrets set "Smtp:AdminRecipient" "YOUR_ADMIN_EMAIL" --project api
   dotnet user-secrets set "Smtp:UseStartTls" "true" --project api
   ```

   The Admin password must satisfy Identity's policy: at least 12 characters
   with uppercase, lowercase, a digit, and a non-alphanumeric character.
   Keep SMTP credentials out of source control. The equivalent environment
   variable names use double underscores, such as `Smtp__Host` and
   `Smtp__Password`. `Jwt:LifetimeMinutes` defaults to 60 and
   `BootstrapAdmin:FullName` defaults to `Viadhai Farms Admin`. SMTP settings
   are optional while developing; without valid settings, enquiries are still
   saved and the notification failure is logged.

3. Run the API and Angular client in separate terminals:

   ```sh
   dotnet run --project api
   ```

   ```sh
   cd client
   npm install
   npm start
   ```

   The API listens at `http://localhost:5050`; Angular listens at
   `http://localhost:4200`. EF Core applies migrations and seeds roles/Admin
   before the API begins serving requests.

## Single-site MonsterASP.NET deployment

MonsterASP.NET blocks `npm` from its .NET build process. Build the Angular
production files locally and copy them into the API's `wwwroot` before pushing:

```sh
cd Viadhai-Farms_V1/client
npm ci
npm run build:monster
```

Commit the generated `api/wwwroot` files with the source changes each time the
Angular app changes. Monster then only needs to publish the .NET project; it
does not need Node.js or npm. In Git deploy, select
`Viadhai-Farms_V1/api/ViadhaiFarms.Api.csproj` as the .NET application.

Set production secrets as website environment variables, including
`ConnectionStrings__Default`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`,
`BootstrapAdmin__Email`, and `BootstrapAdmin__Password`. The API applies its
EF Core migrations and seeds the initial roles, Admin, and sample products on
startup. Configure `Storage__ProductImagesPath` to a writable persistent
directory such as `App_Data/ProductImages`; image files are stored separately
from SQL Server and must be backed up separately. Optional overrides include
`Jwt__LifetimeMinutes` (default `60`) and `BootstrapAdmin__FullName` (default
`Viadhai Farms Admin`).

The Angular app calls `/api` on the same origin, and ASP.NET serves Angular
routes through `index.html`. Local `npm start` uses the Angular dev-server
proxy to forward `/api` requests to `http://localhost:5050`. CORS is disabled
by default for same-origin production requests; if the client is hosted on a
different origin, set `Cors__AllowedOrigins__0` to that exact origin.

## API endpoints and access

| Method | Path                                          | Allowed role                         |
| ------ | --------------------------------------------- | ------------------------------------ |
| GET    | `/health`                                     | Public                               |
| POST   | `/api/auth/register`                          | Public; creates a Customer           |
| POST   | `/api/auth/login`                             | Public                               |
| POST   | `/api/auth/admins`                            | Admin                                |
| GET    | `/api/auth/admins/{id}`                       | Admin                                |
| GET    | `/api/auth/me`                                | Customer, Admin                      |
| GET    | `/api/public/products`                        | Public; Home-page summaries          |
| GET    | `/api/public/products/images/{fileName}`      | Public; Home-page images             |
| GET    | `/api/products`                               | Customer, Admin                      |
| GET    | `/api/products/{id}`                          | Customer, Admin                      |
| GET    | `/api/products/images/{fileName}`             | Customer, Admin                      |
| POST   | `/api/admin/products`                         | Admin                                |
| PUT    | `/api/admin/products/{id}`                    | Admin                                |
| DELETE | `/api/admin/products/{id}`                    | Admin (soft delete)                  |
| POST   | `/api/admin/products/{id}/images`             | Admin                                |
| DELETE | `/api/admin/products/{id}/images/{imageId}`   | Admin                                |
| GET    | `/api/about`                                  | Customer, Admin                      |
| GET    | `/api/admin/about`                            | Admin                                |
| GET    | `/api/admin/about/{id}`                       | Admin                                |
| POST   | `/api/admin/about`                            | Admin                                |
| PUT    | `/api/admin/about/{id}`                       | Admin                                |
| DELETE | `/api/admin/about/{id}`                       | Admin                                |
| POST   | `/api/enquiries`                              | Customer                             |
| GET    | `/api/enquiries/{id}`                         | Owning Customer, Admin (any enquiry) |
| GET    | `/api/admin/customers`                        | Admin                                |
| GET    | `/api/admin/customers/countries`              | Admin                                |
| GET    | `/api/admin/customers/export.xlsx`            | Admin                                |
| GET    | `/api/admin/customers/{customerId}/enquiries` | Admin                                |
| GET    | `/api/admin/enquiries`                        | Admin                                |

OpenAPI is available at `/openapi/v1.json` in Development. The API independently
validates JWT signatures and role claims; Angular guards are not an API security
boundary. Public endpoints are callable without a JWT; the public product
summary and image endpoints supply only the teaser content displayed on Home.
Identity hashes passwords and applies lockout after repeated failed sign-in
attempts. Unhandled API exceptions are logged server-side and return a generic
Problem Details response without exception details.

Enquiry submission is limited to 5 attempts per Customer per 5 minutes. The
API saves the enquiry before sending the SMTP notification to the configured
Admin recipient; a mail failure does not remove the enquiry. Image uploads
allow up to 10 JPEG, PNG, or WebP files per request, at 5 MiB per file, with a
55 MiB request-body limit.

## Angular routes

- `/` — Home, all roles
- `/register`, `/login` — Guest-only; customer form captures company, country,
  international mobile (`+` country code), password, and optional unchecked-by-default marketing consent
- `/products`, `/products/:id`, `/about` — Customer or Admin
- `/admin/products`, `/admin/about`, `/admin/customers`,
  `/admin/customers/:id/enquiries`, `/admin/enquiries`, `/admin/accounts/new` — Admin
- `/enquiries/new` — redirects to `/products`; unknown paths redirect to `/`

Product details provide an enquiry dialog prefilled from the signed-in
Customer's profile. `/enquiries/new` redirects to `/products`. The Admin
`/admin/products` route provides product CRUD and image management.
The Admin customer directory supports search, country and registration-date
filters, paging, customer enquiry history, and filtered Excel export. The
separate Admin enquiries page lists all customer enquiries. Customer API
responses and exports omit passwords and Identity hashes; Excel text cells are
written as literal text.
Product images are kept outside the repository in the local application data
directory by default; `Storage:ProductImagesPath` can override that location.
Uploads accept JPEG, PNG, and WebP files up to 5 MiB each, with up to 10 images
per product; the API verifies image signatures/content independently of client
MIME claims. Logout clears the browser session and returns to Home; the JWT is
stateless and is not server-revoked.

## Validation

```sh
dotnet test ViadhaiFarms.sln
cd client
npm test
npm run build
```
