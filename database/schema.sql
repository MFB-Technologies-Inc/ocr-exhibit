-- =============================================
-- OCR Service Database Schema
-- =============================================
-- This schema defines the tables required for the OCR service.
-- Adapt to your database platform (SQL Server, PostgreSQL, MySQL, etc.)
--
-- YOUR_FOREIGN_KEY_REFERENCES_HERE
-- This schema expects foreign keys to:
-- - users table (userId) - for tracking who created tasks
-- - documents table (sourceDocumentId, documentId) - for source files
--
-- You will need to create or reference your own user and document tables,
-- or remove these foreign key constraints if not needed.
-- =============================================

-- =============================================
-- Table: ocr_documents
-- Stores completed OCR document results
-- =============================================
CREATE TABLE [dbo].[ocr_documents]
(
    [id] INT NOT NULL IDENTITY PRIMARY KEY,

    -- YOUR_DOCUMENT_FK_HERE
    -- References your document/file table
    -- Example: FOREIGN KEY ([documentId]) REFERENCES [dbo].[documents] ([id])
    [documentId] INT NOT NULL,

    -- Storage location of the OCR-processed file (relative path or storage key)
    [fileLocation] NVARCHAR(100) NOT NULL,

    -- When the OCR document was created
    [createdAt] DATETIME2(7) NOT NULL,

    -- Size of the OCR output file in bytes
    [contentSize] INT NOT NULL
);

-- Index for looking up OCR documents by source document
CREATE INDEX [IX_ocr_documents_documentId] ON [dbo].[ocr_documents] ([documentId]);

-- =============================================
-- Table: ocr_tasks
-- Stores OCR task metadata and processing status
-- =============================================
CREATE TABLE [dbo].[ocr_tasks] (
    [id] INT NOT NULL IDENTITY PRIMARY KEY,

    -- YOUR_USER_FK_HERE
    -- References your user table for tracking who created the task
    -- Example: FOREIGN KEY ([userId]) REFERENCES [dbo].[users] ([id])
    [userId] INT NOT NULL,

    -- YOUR_DOCUMENT_FK_HERE
    -- References your document/file table (source file to OCR)
    -- Example: FOREIGN KEY ([sourceDocumentId]) REFERENCES [dbo].[documents] ([id])
    [sourceDocumentId] INT NOT NULL,

    -- Result OCR document ID (populated after successful processing)
    -- Foreign key to ocr_documents.id
    [ocrDocumentId] INT NULL DEFAULT 0,

    -- Name of the OCR provider that processed this task
    [ocrProviderName] NVARCHAR(50) NOT NULL,

    -- Task status: 0=Created, 1=Queued, 2=Processing, 3=Completed, 4=Failed, 5=Cancelled
    [taskStatus] SMALLINT NOT NULL DEFAULT 0,

    -- Timestamps for tracking
    [createdAt] DATETIME2 NOT NULL,
    [updatedAt] DATETIME2 NOT NULL,

    -- Service instance GUID for multi-instance processing support
    -- Prevents multiple service instances from processing the same task
    [serviceGuid] NVARCHAR(50) NULL,

    -- Foreign key to ocr_documents (result)
    CONSTRAINT [FK_ocr_tasks_ocr_documents] FOREIGN KEY ([ocrDocumentId])
        REFERENCES [dbo].[ocr_documents] ([id])
);

-- Index for finding tasks by source document
CREATE INDEX [IX_ocr_tasks_sourceDocumentId] ON [dbo].[ocr_tasks] ([sourceDocumentId]);

-- Index for finding tasks by status (for queue polling)
CREATE INDEX [IX_ocr_tasks_taskStatus] ON [dbo].[ocr_tasks] ([taskStatus]);

-- =============================================
-- Table: ocr_queue
-- Message queue table for pending OCR tasks
-- Uses the task ID as primary key (not auto-incrementing)
-- =============================================
CREATE TABLE [dbo].[ocr_queue] (
    -- Matches ocr_tasks.id - NOT auto-incrementing
    [id] INT PRIMARY KEY,

    -- Serialized task JSON (contains task metadata for processing)
    [queueTask] NVARCHAR(500) NOT NULL
);

-- =============================================
-- SQL Queries Used by the Service
-- =============================================
-- These are the key SQL queries referenced in the code via Constants.
-- Adapt the syntax for your database platform if needed.

-- GetQueuedOcrTasks: Fetch batch of queued items
-- SELECT TOP (@BatchSize) * FROM ocr_queue ORDER BY id

-- DeleteQueueItemAtomic: Atomic delete with race condition prevention
-- DELETE FROM ocr_queue OUTPUT deleted.id WHERE id = @Id

-- ClearSqlQueue: Clear all queue entries
-- DELETE FROM ocr_queue

-- OcrTaskStatusUpdate: Atomic status update for task acquisition
-- UPDATE ocr_tasks
-- SET taskStatus = @TaskStatus, updatedAt = @UpdatedAt, serviceGuid = @ServiceGuid, ocrProviderName = @OcrProviderName
-- WHERE id = @Id AND taskStatus = @QueuedStatus

-- OcrGetCountOfTasksInProcessingStatus: Check if processing is active
-- SELECT COUNT(*) FROM ocr_tasks WHERE taskStatus = @QueueTaskStatus

-- =============================================
-- Security Notes
-- =============================================
-- YOUR_DATABASE_PERMISSIONS_HERE
--
-- Grant appropriate permissions to your application's database user:
-- - SELECT, INSERT, UPDATE, DELETE on ocr_documents
-- - SELECT, INSERT, UPDATE, DELETE on ocr_tasks
-- - SELECT, INSERT, DELETE on ocr_queue
--
-- Example (SQL Server):
-- GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[ocr_documents] TO [app_user];
-- GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[ocr_tasks] TO [app_user];
-- GRANT SELECT, INSERT, DELETE ON [dbo].[ocr_queue] TO [app_user];
