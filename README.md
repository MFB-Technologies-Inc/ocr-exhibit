# OCR Service Code Exhibit

An OCR (Optical Character Recognition) service implementation demonstrating enterprise patterns for document processing.

This code will not build out of the box. There are missing pieces, which are documented throughout. It is meant to illustrate the service architecture and to serve as a basis for building a complete service. Note also this code does not actually provide the business logic for the OCR itself, rather for the service that manages it in a robust way. It should also be clear that the architecture used here can be used to provide other queued services than OCR.

This code was written by Jason Swanson at MFB Technologies, Inc. for a production service at MFB. This code is released under the MIT license.

## Overview

This codebase demonstrates key architectural patterns for building an OCR service:

- **REST API** for OCR task management
- **SQL-based message queue** for reliable task processing
- **Background service** with retry logic and multi-instance support
- **Provider pattern** for pluggable OCR engines

## Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                         Client Application                          │
└───────────────────────────────┬─────────────────────────────────────┘
                                │ HTTP
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│                        OcrController                                │
│                     (REST API Endpoints)                            │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│                         OcrService                                  │
│              (Business Logic, Authorization)                        │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
              ┌─────────────────┼─────────────────┐
              │                 │                 │
              ▼                 ▼                 ▼
┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐
│   IDbAccessor   │  │  IQueueService  │  │ IFileService    │
│   (Database)    │  │  (Task Queue)   │  │ (File Storage)  │
└─────────────────┘  └────────┬────────┘  └─────────────────┘
                              │
                              │ TaskDequeued Event
                              ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    OcrBackgroundService                             │
│         (Long-running processor, retry logic)                       │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│                      IOcrProvider                                   │
│           (Pluggable OCR engine implementation)                     │
└─────────────────────────────────────────────────────────────────────┘
```

## Request Flow

1. **Client POSTs** document to `/api/ocr` (file upload or existing document ID)
2. **OcrService** validates request, authorization, and creates task in `ocr_tasks`
3. **Task is serialized** to JSON and inserted into `ocr_queue` table
4. **SqlQueueService polls** the queue table on a configurable interval
5. **TaskDequeued event** is raised when items are found
6. **OcrBackgroundService** processes the task using configured OCR provider
7. **Result is stored** in `ocr_documents`, task status updated to Completed
8. **Client polls** `/api/ocr?ids=X` to check status and retrieve results

## Key Patterns

### SQL-Based Pub/Sub Queue

The queue uses a database table as a durable message store, providing:

- **Durability**: Tasks survive service restarts
- **Visibility**: Easy monitoring via SQL queries
- **Atomicity**: Prevents race conditions with OUTPUT clause

```sql
-- Atomic dequeue preventing duplicate processing
DELETE FROM ocr_queue OUTPUT deleted.id WHERE id = @Id
```

### Provider Pattern

The `IOcrProvider` interface allows pluggable OCR engines:

```csharp
public interface IOcrProvider
{
    string Name { get; }
    Task ProcessAsync(int taskId, Document source, Stream input, Stream output, CancellationToken ct);
}
```

Add new providers by:

1. Implementing `IOcrProvider`
2. Adding enum value to `OcrProviderType`
3. Registering in `OcrProviderFactory`

### Multi-Instance Support

Background service supports horizontal scaling:

- Each instance has a unique `ServiceGuid`
- Atomic SQL updates prevent task collisions
- Tasks record which instance is processing them

## Directory Structure

```
ocr-exhibit/
├── README.md                          # This file
├── LICENSE.md                         # License
├── database/
│   └── schema.sql                     # Database schema
├── domains/
│   └── ocr/
│       ├── api/                       # REST service layer
│       │   ├── IOcrService.cs
│       │   ├── OcrService.cs
│       │   ├── OcrCreateRequest.cs
│       │   └── OcrTaskResource.cs
│       ├── background_service/        # Background processor
│       │   ├── OcrBackgroundService.cs
│       │   ├── OcrServiceSettings.cs
│       │   └── ...
│       ├── common/                    # Shared models
│       │   ├── OcrCommonMethods.cs
│       │   ├── OcrDocument.cs
│       │   ├── OcrQueueTask.cs
│       │   └── ...
│       └── providers/                 # OCR engine integration
│           ├── IOcrProvider.cs
│           ├── OcrProviderFactory.cs
│           ├── OcrProviderSettings.cs
│           └── ...
├── infrastructure/
│   ├── queue/                         # Queue infrastructure
│   │   ├── IQueueService.cs
│   │   ├── SqlQueueService.cs
│   │   ├── BaseQueueTask.cs
│   │   └── ...
│   └── sql/
│       └── IDbAccessor.cs             # Data access interface
└── controllers/
    └── OcrController.cs               # REST API endpoints
```

## Implementation Notes

### Authorization (`YOUR_AUTHORIZATION_LOGIC_HERE`)

Authorization logic has been abstracted. Search for `YOUR_AUTHORIZATION_LOGIC_HERE` to find locations requiring your access control implementation.

Key authorization points:

- `OcrCommonMethods.ValidateUserHasReadAccess()` - Document read access
- `OcrCommonMethods.ValidateUserHasModifyAccess()` - Document write access
- `OcrController` class - Add `[Authorize]` attributes

### Data Access (`YOUR_DATA_ACCESS_IMPLEMENTATION_HERE`)

Implement `IDbAccessor` interface with your preferred data access strategy:

- **Dapper + SimpleCRUD** (lightweight)
- **Entity Framework Core** (full ORM)
- **ADO.NET** (maximum control)

See `IDbAccessor.cs` for detailed implementation guidance.

### OCR Provider (`YOUR_OCR_PROVIDER_HERE`)

Implement `IOcrProvider` interface with your chosen OCR SDK:

- **Tesseract** (open source, local processing)
- **Azure Computer Vision** (cloud-based)
- **AWS Textract** (cloud-based)
- **Google Cloud Vision** (cloud-based)

See `OcrProviderFactory.cs` and `OcrProviderSettings.cs` for configuration guidance.

## Configuration

### appsettings.json Example

```json
{
  "OcrService": {
    "EnableOcrService": true,
    "EnableOcrBackgroundService": true,
    "MaxOcrRetryAttempts": 3,
    "RetryDelay": 1000,
    "OverwriteOcrDocuments": false,
    "OcrProviders": ["Default"]
  },
  "QueueServiceSettings": {
    "MaximumQueueServiceBatchSize": 1,
    "QueuePollingInterval": 5
  },
  "OcrProviderSettings": {
    "ModelPath": "/app/ocr-models",
    "OcrLanguageModel": "eng",
    "OcrDPI": 300
  }
}
```

### Environment Variables

For sensitive configuration (license keys, connection strings):

```bash
# Database connection
export ConnectionStrings__DefaultConnection="Server=...;Database=...;"

# OCR license key (if using commercial SDK)
export OCR_LICENSE_KEY="your-license-key"
```

## API Endpoints

| Method | Endpoint                                  | Description                               |
| ------ | ----------------------------------------- | ----------------------------------------- |
| GET    | `/api/ocr?ids=1,2,3`                      | Get OCR task status                       |
| GET    | `/api/ocr/ocrdocument?sourceDocumentId=X` | Get completed OCR results                 |
| POST   | `/api/ocr`                                | Create new OCR task (multipart/form-data) |
| DELETE | `/api/ocr?ids=1,2,3`                      | Cancel queued tasks                       |
| DELETE | `/api/ocr/clear`                          | Cancel all queued tasks                   |

## Task Status Lifecycle

```
Created (0) → Queued (1) → Processing (2) → Completed (3)
                                         → Failed (4)
                                         → Cancelled (5)
```

## Dependencies

- .NET 8.0+
- SQL Server (or adapt schema for other databases)
- Newtonsoft.Json (for queue serialization)
- NodaTime (for timestamp handling)
- Swashbuckle (for API documentation)
