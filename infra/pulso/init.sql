-- Executed by the official postgres entrypoint on an empty volume only.
\set ON_ERROR_STOP on
\set runtime_password `cat /run/secrets/runtime`
\set migration_password `cat /run/secrets/migration`
\set wallet_runtime_password `cat /run/secrets/wallet_runtime`
\set wallet_migration_password `cat /run/secrets/wallet_migration`
\set expense_runtime_password `cat /run/secrets/expense_runtime`
\set expense_migration_password `cat /run/secrets/expense_migration`
\set income_runtime_password `cat /run/secrets/income_runtime`
\set income_migration_password `cat /run/secrets/income_migration`
BEGIN;
REVOKE ALL ON DATABASE pulso FROM PUBLIC;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
CREATE ROLE fa_identity LOGIN PASSWORD :'runtime_password';
CREATE ROLE fa_identity_migration LOGIN PASSWORD :'migration_password';
GRANT CONNECT ON DATABASE pulso TO fa_identity, fa_identity_migration;
CREATE SCHEMA fa_identity AUTHORIZATION fa_identity_migration;
REVOKE ALL ON SCHEMA fa_identity FROM PUBLIC;
GRANT USAGE ON SCHEMA fa_identity TO fa_identity;
CREATE ROLE fa_wallet LOGIN PASSWORD :'wallet_runtime_password';
CREATE ROLE fa_wallet_migration LOGIN PASSWORD :'wallet_migration_password';
GRANT CONNECT ON DATABASE pulso TO fa_wallet, fa_wallet_migration;
CREATE SCHEMA fa_wallet AUTHORIZATION fa_wallet_migration;
REVOKE ALL ON SCHEMA fa_wallet FROM PUBLIC;
GRANT USAGE ON SCHEMA fa_wallet TO fa_wallet;
CREATE ROLE fa_expense LOGIN PASSWORD :'expense_runtime_password';
CREATE ROLE fa_expense_migration LOGIN PASSWORD :'expense_migration_password';
GRANT CONNECT ON DATABASE pulso TO fa_expense, fa_expense_migration;
CREATE SCHEMA fa_expense AUTHORIZATION fa_expense_migration;
REVOKE ALL ON SCHEMA fa_expense FROM PUBLIC;
GRANT USAGE ON SCHEMA fa_expense TO fa_expense;
CREATE ROLE fa_income LOGIN PASSWORD :'income_runtime_password';
CREATE ROLE fa_income_migration LOGIN PASSWORD :'income_migration_password';
GRANT CONNECT ON DATABASE pulso TO fa_income, fa_income_migration;
CREATE SCHEMA fa_income AUTHORIZATION fa_income_migration;
REVOKE ALL ON SCHEMA fa_income FROM PUBLIC;
GRANT USAGE ON SCHEMA fa_income TO fa_income;
COMMIT;
