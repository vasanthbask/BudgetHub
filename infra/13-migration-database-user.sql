-- Lets the migration job change tables. The API keeps its smaller set of permissions.
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'id-budgethub-migrate-dev')
    CREATE USER [id-budgethub-migrate-dev] FROM EXTERNAL PROVIDER;

ALTER ROLE db_ddladmin   ADD MEMBER [id-budgethub-migrate-dev];
ALTER ROLE db_datareader ADD MEMBER [id-budgethub-migrate-dev];
ALTER ROLE db_datawriter ADD MEMBER [id-budgethub-migrate-dev];

SELECT u.name AS [User], r.name AS [Role]
FROM sys.database_role_members AS m
JOIN sys.database_principals AS u ON u.principal_id = m.member_principal_id
JOIN sys.database_principals AS r ON r.principal_id = m.role_principal_id
WHERE u.name LIKE N'id-budgethub-%'
ORDER BY u.name, r.name;