DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'Ai') THEN
        CREATE SCHEMA "Ai";
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS "Ai"."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20261219055835_InitialAiConsultations') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'Ai') THEN
            CREATE SCHEMA "Ai";
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20261219055835_InitialAiConsultations') THEN
    CREATE TABLE "Ai"."Consultations" (
        "Id" uuid NOT NULL,
        "Type" character varying(40) NOT NULL,
        "Reference" character varying(120),
        "PromptName" character varying(80) NOT NULL,
        "PromptHash" char(64),
        "Model" character varying(80),
        "InputTokens" bigint,
        "OutputTokens" bigint,
        "Status" character varying(20) NOT NULL,
        "Error" character varying(40),
        "ErrorDetail" character varying(2000),
        "Attempts" integer NOT NULL,
        "RequestedBy" character varying(120) NOT NULL,
        "RequestedAt" timestamp with time zone NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "DurationMs" bigint,
        CONSTRAINT "PK_Consultations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20261219055835_InitialAiConsultations') THEN
    CREATE INDEX "IX_Consultations_Reference" ON "Ai"."Consultations" ("Reference");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20261219055835_InitialAiConsultations') THEN
    CREATE INDEX "IX_Consultations_RequestedAt_Model" ON "Ai"."Consultations" ("RequestedAt", "Model");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20261219055835_InitialAiConsultations') THEN
    INSERT INTO "Ai"."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219055835_InitialAiConsultations', '10.0.11');
    END IF;
END $EF$;
COMMIT;

