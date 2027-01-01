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

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20270101054542_AddConsultationComplements') THEN
    CREATE TABLE "Ai"."ConsultationComplements" (
        "ConsultationId" uuid NOT NULL,
        "Position" integer NOT NULL,
        "PromptName" character varying(80) NOT NULL,
        "Title" character varying(100) NOT NULL,
        "PromptHash" char(64) NOT NULL,
        CONSTRAINT "PK_ConsultationComplements" PRIMARY KEY ("ConsultationId", "Position"),
        CONSTRAINT "FK_ConsultationComplements_Consultations_ConsultationId" FOREIGN KEY ("ConsultationId") REFERENCES "Ai"."Consultations" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20270101054542_AddConsultationComplements') THEN
    CREATE INDEX "IX_ConsultationComplements_PromptName_PromptHash" ON "Ai"."ConsultationComplements" ("PromptName", "PromptHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "Ai"."__EFMigrationsHistory" WHERE "MigrationId" = '20270101054542_AddConsultationComplements') THEN
    INSERT INTO "Ai"."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20270101054542_AddConsultationComplements', '10.0.11');
    END IF;
END $EF$;
COMMIT;

