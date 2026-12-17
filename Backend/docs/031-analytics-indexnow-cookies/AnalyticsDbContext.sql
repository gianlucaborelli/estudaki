CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'Analytics') THEN
            CREATE SCHEMA "Analytics";
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE TABLE "Analytics"."AnonymousVisitors" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "LastSeenAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_AnonymousVisitors" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE TABLE "Analytics"."VisitorSessions" (
        "Id" uuid NOT NULL,
        "VisitorId" uuid NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "LastActivityAt" timestamp with time zone NOT NULL,
        "EndedAt" timestamp with time zone,
        CONSTRAINT "PK_VisitorSessions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_VisitorSessions_AnonymousVisitors_VisitorId" FOREIGN KEY ("VisitorId") REFERENCES "Analytics"."AnonymousVisitors" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE TABLE "Analytics"."QuestionAttempts" (
        "Id" uuid NOT NULL,
        "SessionId" uuid NOT NULL,
        "QuestionId" character varying(200) NOT NULL,
        "OptionSelected" character varying(200) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_QuestionAttempts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_QuestionAttempts_VisitorSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "Analytics"."VisitorSessions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE TABLE "Analytics"."QuestionViews" (
        "Id" uuid NOT NULL,
        "SessionId" uuid NOT NULL,
        "QuestionId" character varying(200) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_QuestionViews" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_QuestionViews_VisitorSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "Analytics"."VisitorSessions" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE UNIQUE INDEX "IX_QuestionAttempts_SessionId_QuestionId" ON "Analytics"."QuestionAttempts" ("SessionId", "QuestionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE UNIQUE INDEX "IX_QuestionViews_SessionId_QuestionId" ON "Analytics"."QuestionViews" ("SessionId", "QuestionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    CREATE INDEX "IX_VisitorSessions_VisitorId_EndedAt" ON "Analytics"."VisitorSessions" ("VisitorId", "EndedAt") WHERE "EndedAt" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130022341_InitAnalytics') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261130022341_InitAnalytics', '10.0.11');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130032218_AddQuestionViewContext') THEN
    DROP INDEX "Analytics"."IX_QuestionViews_SessionId_QuestionId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130032218_AddQuestionViewContext') THEN
    ALTER TABLE "Analytics"."QuestionViews" ADD "Context" character varying(20) NOT NULL DEFAULT 'Direct';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130032218_AddQuestionViewContext') THEN
    CREATE UNIQUE INDEX "IX_QuestionViews_SessionId_QuestionId_Context" ON "Analytics"."QuestionViews" ("SessionId", "QuestionId", "Context");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261130032218_AddQuestionViewContext') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261130032218_AddQuestionViewContext', '10.0.11');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    ALTER TABLE "Analytics"."QuestionViews" ALTER COLUMN "SessionId" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    ALTER TABLE "Analytics"."QuestionAttempts" ALTER COLUMN "SessionId" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    CREATE INDEX "IX_VisitorSessions_StartedAt" ON "Analytics"."VisitorSessions" ("StartedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    CREATE INDEX "IX_QuestionViews_CreatedAt" ON "Analytics"."QuestionViews" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    CREATE INDEX "IX_QuestionAttempts_CreatedAt" ON "Analytics"."QuestionAttempts" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261217195412_AnonymousEventsAndIndexes') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261217195412_AnonymousEventsAndIndexes', '10.0.11');
    END IF;
END $EF$;
COMMIT;

