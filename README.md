# Digital Twin Warehouse

A warehouse management demo combining a React interface, a Unity 3D warehouse,
an ASP.NET Core API and PostgreSQL.

**[Live demo](https://zetzilin.com/warehouse/)** ·
**[Portfolio](https://zetzilin.com/)**

The public demo uses shared inventory. Visitor actions can affect other visitors.
Demo credentials are shown on the portfolio page; use your own passwords when
running a separate installation.

## Features

- Cookie-based employee and administrator sign-in.
- Inventory overview, categories, filtering and 3D box focus.
- Inbound, transfer and outbound requests with approval and history.
- Background execution of approved operations.
- Request cancellation and prevention of administrators reviewing their own requests.

## Source layout

| Directory | Contents |
| --- | --- |
| `Assets/`, `Packages/`, `ProjectSettings/` | Unity source project |
| `web/` | React, TypeScript and Vite frontend |
| `backend/DigitalTwinWarehouse.Api/` | API, background worker and EF Core migrations |
| `Assets/ThirdParty/` | Third-party asset attribution |

Generated Unity/Web builds, dependency directories, database contents and
production configuration are not included. This is source code, not a ready-to-run
copy of the hosted environment.

## Requirements

- Unity **6000.3.13f1** with Web Build Support.
- .NET **10 SDK**.
- PostgreSQL (the hosted demo uses PostgreSQL 18).
- Node.js **22.12 or newer** and npm.
- EF Core CLI 10 for applying migrations.

## Local setup

Commands below use PowerShell, starting at the repository root. Use a new local
database rather than the public demo database.

### 1. Database and API

Create an empty PostgreSQL database, for example `warehouse_dev`, using a local
PostgreSQL account that can create tables. Keep its connection string out of Git.

```powershell
$api = "backend/DigitalTwinWarehouse.Api/DigitalTwinWarehouse.Api.csproj"
dotnet restore $api
dotnet user-secrets set "ConnectionStrings:WarehouseDatabase" "Host=localhost;Port=5432;Database=warehouse_dev;Username=YOUR_LOCAL_USER;Password=YOUR_LOCAL_PASSWORD" --project $api
```

Replace the placeholders locally. For interactive secret entry, .NET also supports
setting secrets through your IDE. Do not paste real credentials into issues or commits.

Install the EF CLI if it is not already available:

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

Apply the schema, seed the warehouse layout, and create initial application accounts:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project $api
dotnet run --project $api --no-launch-profile -- --SeedLayout=true
dotnet run --project $api --no-launch-profile -- --CreateWarehouseAccounts=true
```

Account setup prompts for passwords for `EMPLOYEE-001` and `ADMIN-001` and skips
accounts that already exist. It must run in an interactive terminal. The layout
seed creates warehouse `WH-001`; it does not import the hosted demo's inventory
or request history.

Start the API and leave this terminal running:

```powershell
dotnet run --project $api --no-launch-profile --urls http://localhost:5107
```

An unauthenticated request to `/session` returning **401** is expected.

### 2. Unity Web build

1. Open the repository root in Unity Hub using Unity 6000.3.13f1.
2. Open **File → Build Profiles**, select **Web**, and switch platform.
3. Include `Assets/Scenes/WarehouseMain.unity` in the scene list.
4. In Player Settings, select the custom **WarehouseWeb** template. It exposes
   `window.unityInstance`, which the React iframe bridge needs.
5. For a straightforward first build, use **Compression Format: Disabled** and
   turn Development Build off.
6. Build into `web/public/unity/` so that `index.html`, `Build/` and
   `TemplateData/` are directly inside that directory.

Build files must remain together; the generated `index.html` references its own
build filenames. Unity fetches `/api/warehouses/WH-001/snapshot` on the same origin.
The full API-backed interaction should be tested inside the React page after sign-in.

### 3. Frontend

In a second terminal at the repository root:

```powershell
npm --prefix web ci
npm --prefix web run dev
```

Open the URL printed by Vite and sign in with the accounts you created. Vite
proxies `/api/*` to the local API and removes the `/api` prefix.

Build for a domain root:

```powershell
npm --prefix web run build
```

Or build for the hosted demo's subdirectory:

```powershell
npm --prefix web run build -- --base=/warehouse/
```

Output is in `web/dist/`. The Unity iframe follows Vite's base path; API calls
remain rooted at `/api/*`. See [frontend notes](web/README.md) for UI details.

## Hosted architecture

The demo uses private S3 static files behind CloudFront, an EC2-hosted Nginx/API,
and private RDS PostgreSQL. CloudFront routes `/api/*` without caching and forwards
the session cookie and required request headers. Nginx removes `/api` before proxying.
POST requests require `X-Warehouse-Request: 1`.

This repository is an educational/demo application, not a turnkey hardened service.
For your own deployment, configure HTTPS, trusted forwarded headers, Secure cookies,
persistent Data Protection keys, restricted network access and database backups.
Use a limited database login for normal API operation and a separate account for
schema migrations. Keep passwords, origin verification values and private keys out
of the repository. The public demo's shared credentials are not suitable for private data.

## License and third-party assets

Original project code is licensed under the [MIT License](LICENSE).
Third-party assets, fonts, Unity components and dependencies retain their own
licenses; the MIT grant does not replace those terms.

- Warehouse Shelving Unit by **jimbogies**: CC BY 4.0. Source, attribution and
  modifications are recorded in
  [THIRD_PARTY_NOTICES.txt](Assets/ThirdParty/THIRD_PARTY_NOTICES.txt).
- TextMesh Pro fonts include license notices alongside their font files.
- Unity-provided templates, samples and other bundled assets remain subject to
  their applicable licenses. Check upstream terms before redistributing them separately.
