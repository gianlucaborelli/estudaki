START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    CREATE TABLE "Questions"."QuestionAiConsultations" (
        "Id" uuid NOT NULL,
        "QuestionId" character varying(24) NOT NULL,
        "PublicNoticeId" character varying(24) NOT NULL,
        "Type" character varying(40) NOT NULL,
        "Status" character varying(20) NOT NULL,
        "Error" character varying(40),
        "RequestedBy" character varying(120) NOT NULL,
        "RequestedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "DecidedAt" timestamp with time zone,
        CONSTRAINT "PK_QuestionAiConsultations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    CREATE TABLE "Questions"."QuestionAiConsultationDecisions" (
        "ConsultationId" uuid NOT NULL,
        "Field" character varying(60) NOT NULL,
        "Decision" character varying(10) NOT NULL,
        "DecidedBy" character varying(120) NOT NULL,
        "DecidedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_QuestionAiConsultationDecisions" PRIMARY KEY ("ConsultationId", "Field"),
        CONSTRAINT "FK_QuestionAiConsultationDecisions_QuestionAiConsultations_Con~" FOREIGN KEY ("ConsultationId") REFERENCES "Questions"."QuestionAiConsultations" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    CREATE INDEX "IX_QuestionAiConsultations_PublicNoticeId_Status" ON "Questions"."QuestionAiConsultations" ("PublicNoticeId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    CREATE INDEX "IX_QuestionAiConsultations_QuestionId_RequestedAt" ON "Questions"."QuestionAiConsultations" ("QuestionId", "RequestedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    CREATE UNIQUE INDEX "UX_QuestionAiConsultations_Open" ON "Questions"."QuestionAiConsultations" ("QuestionId", "Type") WHERE "Status" IN ('Pending','AwaitingDecision');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261219060612_AddQuestionAiConsultations') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219060612_AddQuestionAiConsultations', '10.0.11');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261220005153_AddQuestionReviewChangesAndNotes') THEN
    ALTER TABLE "Questions"."QuestionAiConsultationDecisions" ALTER COLUMN "Decision" TYPE character varying(20);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261220005153_AddQuestionReviewChangesAndNotes') THEN
    CREATE TABLE "Questions"."QuestionAiConsultationChangeDecisions" (
        "ChangeId" character varying(40) NOT NULL,
        "ConsultationId" uuid NOT NULL,
        "Field" character varying(60) NOT NULL,
        "Decision" character varying(10) NOT NULL,
        "Removed" text NOT NULL,
        "Inserted" text NOT NULL,
        CONSTRAINT "PK_QuestionAiConsultationChangeDecisions" PRIMARY KEY ("ConsultationId", "Field", "ChangeId"),
        CONSTRAINT "FK_QuestionAiConsultationChangeDecisions_QuestionAiConsultatio~" FOREIGN KEY ("ConsultationId", "Field") REFERENCES "Questions"."QuestionAiConsultationDecisions" ("ConsultationId", "Field") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261220005153_AddQuestionReviewChangesAndNotes') THEN
    CREATE TABLE "Questions"."QuestionReviewNotes" (
        "Id" uuid NOT NULL,
        "TargetType" character varying(20) NOT NULL,
        "TargetId" character varying(24) NOT NULL,
        "Field" character varying(60) NOT NULL,
        "Removed" text NOT NULL,
        "Inserted" text NOT NULL,
        "ContextBefore" character varying(400) NOT NULL,
        "ContextAfter" character varying(400) NOT NULL,
        "Note" character varying(500) NOT NULL,
        "ConsultationId" uuid NOT NULL,
        "CreatedBy" character varying(120) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_QuestionReviewNotes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261220005153_AddQuestionReviewChangesAndNotes') THEN
    CREATE INDEX "IX_QuestionReviewNotes_TargetType_TargetId" ON "Questions"."QuestionReviewNotes" ("TargetType", "TargetId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261220005153_AddQuestionReviewChangesAndNotes') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261220005153_AddQuestionReviewChangesAndNotes', '10.0.11');
    END IF;
END $EF$;
COMMIT;

