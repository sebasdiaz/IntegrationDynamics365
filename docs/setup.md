# Setup Guide — DualWriteMapper Infrastructure

## Prerequisites

- Azure CLI (`az`) >= 2.60
- Azure Developer CLI (`azd`) >= 1.10
- Bicep CLI (installed automatically by `az bicep install`)
- Access to an Azure subscription
- Access to a Dynamics 365 F&O environment (System Administrator or read role)
- Access to a Dataverse / Power Platform environment (System Customizer or read role)

---

## Step 1 — Create the Entra ID App Registration

1. Go to **Azure Portal → Entra ID → App registrations → New registration**
2. Name: `DualWriteMapper-API`
3. Supported account types: Single tenant
4. Click **Register**
5. Note the **Application (client) ID** — you'll need this for parameters
6. Go to **Certificates & secrets → New client secret** → copy the value immediately

### Expose an API scope
1. **Expose an API → Add a scope**
2. Application ID URI: `api://<client-id>` (auto-filled)
3. Scope name: `Mappings.ReadWrite`
4. Who can consent: Admins and users
5. Save

### API Permissions for F&O (application permission)
1. **API permissions → Add a permission → APIs my organization uses**
2. Search for your F&O app (`Dynamics ERP` or by URL)
3. Add **Application permission**: `AXServiceOperation` or `user_impersonation`

### API Permissions for Dataverse (application permission)
1. **Add a permission → Dynamics CRM**
2. Add **Application permission**: `user_impersonation`
3. **Grant admin consent**

---

## Step 2 — Register the Service Principal in F&O

1. In D365 F&O: **System Administration → Azure Active Directory Applications**
2. Click **New**
3. Client ID: paste the App Registration client ID
4. Name: `DualWriteMapper-API`
5. User ID: assign a system user with read access to metadata

---

## Step 3 — Register the Service Principal in Dataverse

1. **Power Platform Admin Center → Environments → [your env] → Settings → Users + permissions → Application users**
2. **New app user → Add an app** → search for `DualWriteMapper-API`
3. Assign **System Customizer** security role (read-only metadata access)

---

## Step 4 — Store Secrets in Key Vault

After deploying infra (Step 5), add these secrets to the Key Vault:

```bash
KV_NAME="dwm-dev-kv"   # from Bicep output keyVaultName

az keyvault secret set --vault-name $KV_NAME --name "fo-client-id"     --value "<fo-app-client-id>"
az keyvault secret set --vault-name $KV_NAME --name "fo-client-secret" --value "<fo-client-secret>"
az keyvault secret set --vault-name $KV_NAME --name "dv-client-id"     --value "<dv-app-client-id>"
az keyvault secret set --vault-name $KV_NAME --name "dv-client-secret" --value "<dv-client-secret>"
```

> For F&O and Dataverse you can use the same App Registration (same client ID/secret), or separate ones.

---

## Step 5 — Deploy Infrastructure

```bash
# Log in
az login
azd auth login

# Set environment values (first time)
azd env new dev
azd env set AZURE_LOCATION eastus2
azd env set AZURE_SUBSCRIPTION_ID <your-subscription-id>

# Provision Azure resources
azd provision --parameters infra/parameters/dev.bicepparam

# OR using az CLI directly:
az group create --name rg-dwm-dev --location eastus2
az deployment group create \
  --resource-group rg-dwm-dev \
  --template-file infra/main.bicep \
  --parameters infra/parameters/dev.bicepparam
```

---

## Step 6 — Assign Cosmos DB Data Contributor Role

Bicep cannot assign Cosmos DB built-in SQL roles directly. Run this after deployment:

```bash
COSMOS_NAME=$(az deployment group show -g rg-dwm-dev -n main --query properties.outputs.cosmosAccountName.value -o tsv)
SWA_PRINCIPAL=$(az deployment group show -g rg-dwm-dev -n main --query properties.outputs.staticWebAppPrincipalId.value -o tsv)
RG="rg-dwm-dev"
SUB=$(az account show --query id -o tsv)

az cosmosdb sql role assignment create \
  --account-name $COSMOS_NAME \
  --resource-group $RG \
  --role-definition-id 00000000-0000-0000-0000-000000000002 \
  --principal-id $SWA_PRINCIPAL \
  --scope "/subscriptions/$SUB/resourceGroups/$RG/providers/Microsoft.DocumentDB/databaseAccounts/$COSMOS_NAME"
```

---

## Step 7 — Deploy Application Code

```bash
azd deploy
```

Or for CI/CD, the GitHub Actions workflow (`.github/workflows/azure-static-web-apps.yml`) handles this automatically on push to `main`.

---

## Deployed Resources Summary

| Resource | Name pattern | Purpose |
|---|---|---|
| Log Analytics Workspace | `dwm-dev-law` | Logs backend for App Insights |
| Application Insights | `dwm-dev-ai` | Telemetry for Functions + SWA |
| Cosmos DB Account | `dwm-dev-cosmos` | Mapping document storage |
| Key Vault | `dwm-dev-kv` | Secrets (client IDs, secrets) |
| Static Web App | `dwm-dev-swa` | Hosts React UI + Functions API |
