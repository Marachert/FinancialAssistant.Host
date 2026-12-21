FROM mcr.microsoft.com/dotnet/sdk:8.0-bookworm-slim AS build
WORKDIR /src
COPY global.json ./
COPY backend/shared/ backend/shared/
COPY backend/services/identity/ backend/services/identity/
COPY backend/gateways/public-api-gateway/ backend/gateways/public-api-gateway/
RUN dotnet publish backend/services/identity/FinancialAssistant.Identity.Api -c Release -o /out/identity -p:UseAppHost=false
RUN dotnet publish backend/gateways/public-api-gateway/FinancialAssistant.PublicApiGateway -c Release -o /out/gateway -p:UseAppHost=false

FROM build AS records-build
COPY backend/services/audit/FinancialAssistant.Audit.Contracts/ backend/services/audit/FinancialAssistant.Audit.Contracts/
COPY backend/services/transaction-intake/FinancialAssistant.TransactionIntake.Contracts/ backend/services/transaction-intake/FinancialAssistant.TransactionIntake.Contracts/
FROM records-build AS expense-build
COPY backend/services/expense/ backend/services/expense/
RUN dotnet publish backend/services/expense/FinancialAssistant.Expense.Api -c Release -o /out/expense -p:UseAppHost=false

FROM records-build AS income-build
COPY backend/services/income/ backend/services/income/
RUN dotnet publish backend/services/income/FinancialAssistant.Income.Api -c Release -o /out/income -p:UseAppHost=false

FROM build AS wallet-build
COPY backend/services/wallet/ backend/services/wallet/
RUN dotnet publish backend/services/wallet/FinancialAssistant.Wallet.Persistence.Integration -c Release -o /out/wallet -p:UseAppHost=false

FROM wallet-build AS wallet-api-build
RUN dotnet publish backend/services/wallet/FinancialAssistant.Wallet.Api -c Release -o /out/wallet-api -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0-bookworm-slim AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_HTTP_PORTS=8080 DOTNET_EnableDiagnostics=0
WORKDIR /app
USER app

FROM runtime AS wallet
COPY --from=wallet-build /out/wallet .
ENTRYPOINT ["dotnet", "FinancialAssistant.Wallet.Persistence.Integration.dll"]

FROM runtime AS wallet-api
COPY --from=wallet-api-build /out/wallet-api .
ENTRYPOINT ["dotnet", "FinancialAssistant.Wallet.Api.dll", "--environment", "Pulso"]

FROM runtime AS expense
COPY --from=expense-build /out/expense .
ENTRYPOINT ["dotnet", "FinancialAssistant.Expense.Api.dll", "--environment", "Pulso"]

FROM runtime AS income
COPY --from=income-build /out/income .
ENTRYPOINT ["dotnet", "FinancialAssistant.Income.Api.dll", "--environment", "Pulso"]

FROM runtime AS identity
COPY --from=build /out/identity .
ENTRYPOINT ["dotnet", "FinancialAssistant.Identity.Api.dll", "--environment", "Pulso"]

FROM runtime AS gateway
COPY --from=build /out/gateway .
ENTRYPOINT ["dotnet", "FinancialAssistant.PublicApiGateway.dll", "--environment", "Pulso"]
