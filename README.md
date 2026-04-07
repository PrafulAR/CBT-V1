# CBT System v1.0 (LAN / Offline) — ASP.NET + SQL Server

This repository contains **CBT System Version 1.0** designed to run **offline on a Local Area Network (LAN)**:

- **Host/Admin PC** runs **IIS** and **SQL Server**.
- **Client PCs** access the app via browser using `http://<HOST-IP>/`.

## Contents

- `docs/SystemDesign.md` — full system design (modules, flows, schema, UI map, deployment).
- `database/CBT_v1_schema.sql` — SQL Server schema creation script.
- `CBT.Web/` — ASP.NET web application (MVC + JSON APIs + static HTML/CSS/JS).

## Quick start (development)

1. Create DB using `database/CBT_v1_schema.sql` in SQL Server.
2. Update connection string in `CBT.Web/appsettings.json`.
3. Run:

```bash
dotnet run --project CBT.Web
```

Then browse to `http://localhost:xxxx/`.

