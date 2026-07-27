# RotinaC — Gerenciador de Disparos HTTP

ASP.NET Core Minimal APIs + Quartz.NET + SQLite + dashboard dark mode.

## Executar em desenvolvimento

```bash
cd src/RotinaC
dotnet run
```

Abra `http://localhost:5000` (ou a URL exibida no console).

## Publish self-contained

### Windows x64

```bash
dotnet publish src/RotinaC/RotinaC.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
```

### Linux x64

```bash
dotnet publish src/RotinaC/RotinaC.csproj -c Release -r linux-x64 --self-contained true -o publish/linux-x64
```

Os bancos usam SQL Server (`Server=GA;Database=rotinaC`) via connection string em `appsettings.json`. As tabelas da aplicação e do Quartz (`QRTZ_*`) são criadas automaticamente na primeira execução.

## API

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/jobs` | Lista rotinas |
| POST | `/api/jobs` | Cria e agenda |
| PUT | `/api/jobs/{id}` | Atualiza |
| DELETE | `/api/jobs/{id}` | Remove |
| POST | `/api/jobs/{id}/run` | Disparo manual |
| PATCH | `/api/jobs/{id}/toggle` | Ativa/pausa |
| GET | `/api/jobs/{id}/logs` | Logs de execução |

Cron usa o formato Quartz (6 campos), ex.: `0 0/5 * * * ?`.
