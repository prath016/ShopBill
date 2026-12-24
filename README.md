# ShopBill

Billing and inventory app for a small shop. Personal portfolio project, built from scratch with dummy data.

**Stack:** ASP.NET Core 8 Web API, SQL Server, Angular 22, and an optional local AI model (Ollama).

## Features
- **GST invoices:** a stored procedure saves the invoice and reduces stock in one transaction.
- **Safe stock:** stock cannot go negative, even when two users sell the last item together.
- **Price history:** old invoices keep their price and GST rate after a product changes.
- **Roles:** Admin manages products and customers. Staff can add customers and create invoices.
- **Products and customers:** search, add, edit and soft delete.
- **Security:** hashed passwords, HttpOnly login cookie, parameterised SQL.
- **Fill with AI:** paste an order message, and a local model suggests the customer and lines. The API checks every ID and quantity, prices come from the database, and the user reviews before saving.

## Run it
You need Windows, the .NET 8 SDK, SQL Server Express (`.\SQLEXPRESS`) and Node.js. Run these in PowerShell from this folder.

1. Create the database:
   ```powershell
   sqlcmd -S ".\SQLEXPRESS" -E -C -I -i db\01_schema.sql
   sqlcmd -S ".\SQLEXPRESS" -E -C -I -i db\02_invoices.sql
   ```
2. Create your settings file, then open it and choose a password for each demo user:
   ```powershell
   Copy-Item api\appsettings.Development.example.json api\appsettings.Development.json
   ```
3. Start the API. The first start creates the demo users.
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"; dotnet run --project api --no-launch-profile
   ```
4. In a second terminal, install the web packages and start the web app:
   ```powershell
   npm ci --prefix web
   web\dev.cmd
   ```
5. Open http://localhost:4200 (API docs: http://localhost:5080/swagger)

### AI (optional)
Everything else works without it. The model runs on your own computer, so order text is not sent to a cloud service.
1. Install [Ollama](https://ollama.com/download).
2. Download the model (about 2.5 GB):
   ```powershell
   ollama pull qwen3:4b-instruct
   ```

Change the model or address under `Ai` in `api/appsettings.json`.

## Known limits
- The AI feature has been tested with a stand-in server, not yet with the real model.
- The AI sees only the newest 150 customers and 150 products.
- GST is one total. It is not split into CGST, SGST and IGST.
- Invoice numbers can have gaps.

## Next
- PDF and Excel export
- Dashboard
