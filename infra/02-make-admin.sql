-- Gives one confirmed user the Admin role.
DECLARE @Email AS NVARCHAR (256) = N'vasanth.mailme@gmail.com';

INSERT INTO UserRoles (
    UserId,
    RoleId
)
SELECT u.Id,
       r.Id
FROM   Users AS u
       CROSS JOIN Roles AS r
WHERE  u.NormalizedEmail = UPPER(@Email)
       AND u.EmailConfirmed = 1
       AND r.NormalizedName = N'ADMIN'
       AND NOT EXISTS (SELECT 1
                       FROM   UserRoles AS ur
                       WHERE  ur.UserId = u.Id
                              AND ur.RoleId = r.Id);

SELECT u.Email,
       r.Name AS Role
FROM   Users AS u
       INNER JOIN
       UserRoles AS ur
       ON ur.UserId = u.Id
       INNER JOIN
       Roles AS r
       ON r.Id = ur.RoleId
WHERE  u.NormalizedEmail = UPPER(@Email);