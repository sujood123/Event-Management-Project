# Azure Deployment & CI/CD Guide

This project includes a GitHub Actions workflow at `.github/workflows/ci-cd-azure.yml` that builds and tests both the **.NET 10 Web API** and the **React + Vite UI** on every push/PR, and deploys to **Microsoft Azure** on pushes to `main`.

## 1. Azure Resources to Provision

1. **Azure SQL Database** (for `EventManagementDb`)
   - Copy the ADO.NET connection string from the Azure Portal.
2. **Azure App Service (Linux or Windows — .NET 10 LTS)** for `EventManagement.API`
   - In **Environment variables → Connection strings**, add `DefaultConnection` (SQLAzure).
   - In **Environment variables → App settings**, add:
     - `Jwt__Issuer`: `XYZEvents.API`
     - `Jwt__Audience`: `XYZEvents.Client`
     - `Jwt__SecretKey`: `<YOUR_32_PLUS_CHAR_SECRET>`
     - `Cors__AllowedOrigins__0`: `https://<your-static-web-app>.azurestaticapps.net`
   - Download the **Publish Profile** XML from the App Service Overview page.
3. **Azure Static Web Apps** for `frontend/event-management-ui`
   - Copy the **Deployment Token** from the Static Web App Overview page.

## 2. GitHub Repository Secrets & Variables

In your GitHub repository (**Settings → Secrets and variables → Actions**):

### Secrets
| Name | Value |
| :--- | :--- |
| `AZURE_WEBAPP_PUBLISH_PROFILE` | Contents of your Azure App Service `.PublishSettings` XML |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Deployment token from Azure Static Web Apps |

### Variables
| Name | Value |
| :--- | :--- |
| `AZURE_WEBAPP_NAME` | Your Azure App Service name (e.g. `xyz-events-api`) |
| `VITE_API_BASE_URL` | `https://<your-app-service>.azurewebsites.net/api` |
| `ENABLE_AZURE_SWA_DEPLOY` | `true` (enables Static Web App deployment job) |

> **Note:** Until `AZURE_WEBAPP_NAME` and `ENABLE_AZURE_SWA_DEPLOY` are configured, the CI build & test jobs (`backend-ci` and `frontend-ci`) will still run and pass on every push without failing on missing deployment tokens.
