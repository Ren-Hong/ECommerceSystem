$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

Push-Location $PSScriptRoot
try {
    if (-not (Test-Path .env)) {
        $appPassword = 'Aa1!' + [Guid]::NewGuid().ToString('N')
        Set-Content .env "ECS_SQL_APP_PASSWORD=$appPassword"
    }

    $settings = Get-Content .env | ConvertFrom-StringData
    $appPassword = $settings.ECS_SQL_APP_PASSWORD
    if ($appPassword -cnotmatch '\AAa1![a-f0-9]{32}\z') {
        throw 'The local .env must contain the generated ECS_SQL_APP_PASSWORD.'
    }

    docker cp ECommerceSystem.Infrastructure/Persistence/EcsSchema.sql mssql-dev:/tmp/ecs-init-schema.sql
    docker exec mssql-dev sh -c 'SQLCMDPASSWORD=${MSSQL_SA_PASSWORD:-$SA_PASSWORD} /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -f 65001 -i /tmp/ecs-init-schema.sql'

    @"
    IF SUSER_ID(N'ecs_app') IS NULL
        CREATE LOGIN [ecs_app] WITH PASSWORD = '$appPassword', DEFAULT_DATABASE = [ECS];
    GO
    USE [ECS];
    IF USER_ID(N'ecs_app') IS NULL
        CREATE USER [ecs_app] FOR LOGIN [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSACCTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSACCTBL (DTMLASTLOGINAT) TO [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSSTORTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSSTORTBL (NVCHNAME, NVCHDESCRIPTION, DTMUPDATEDAT, VARBAVATAR, VCHAVATARMEDIATYPE, VARBCOVER, VCHCOVERMEDIATYPE) TO [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSLISTBL TO [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSCATGTBL TO [ecs_app];
    GRANT UPDATE (NVCHNAME, INTSORTORDER, BITISACTIVE, TINYICON) ON dbo.ECSCATGTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSLISTBL (NVCHTITLE, NVCHDESCRIPTION, DECPRICE, TINYSTATUS, DTMUPDATEDAT, UIDCATID, INTAVAILABLEQTY) TO [ecs_app];
    GRANT SELECT, INSERT, DELETE ON dbo.ECSLIMGTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSLIMGTBL (INTSORTORDER) TO [ecs_app];
    GRANT SELECT, INSERT, DELETE ON dbo.ECSCARTITMTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSCARTITMTBL (INTQUANTITY) TO [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSORDTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSORDTBL (TINYSTATUS, DTMPAIDAT, DTMSHIPPEDAT, DTMCOMPLETEDAT, DTMCANCELLEDAT) TO [ecs_app];
    GRANT SELECT, INSERT ON dbo.ECSORDITMTBL TO [ecs_app];
    GRANT UPDATE ON dbo.ECSORDITMTBL (DTMRELEASEDAT) TO [ecs_app];
    GO
"@ | docker exec -i mssql-dev sh -c 'SQLCMDPASSWORD=${MSSQL_SA_PASSWORD:-$SA_PASSWORD} /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b'

    @{
        'ConnectionStrings:EcsDatabase' = "Server=127.0.0.1,1433;Database=ECS;User ID=ecs_app;Password=$appPassword;Encrypt=True;TrustServerCertificate=True"
    } | ConvertTo-Json -Compress | dotnet user-secrets set --project ECommerceSystem.Web
}
finally {
    Pop-Location
}







