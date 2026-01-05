#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ocrapp.infrastructure.sql;

/// <summary>
/// Generic CRUD interface for data access operations
/// </summary>
/// <remarks>
/// YOUR_DATA_ACCESS_IMPLEMENTATION_HERE
///
/// This interface abstracts database operations used throughout the OCR service.
/// You can implement this using any data access strategy:
///
/// Implementation Options:
/// 1. Dapper with SimpleCRUD (lightweight, requires SQL knowledge)
/// 2. Entity Framework Core (full ORM, code-first or database-first)
/// 3. Raw ADO.NET (maximum control, more boilerplate)
/// 4. Other micro-ORMs (PetaPoco, ServiceStack.OrmLite, etc.)
///
/// Key Implementation Patterns:
///
/// GET Operations:
/// - Get&lt;T&gt;(id): SELECT * FROM [TableName] WHERE Id = @id
/// - GetAll&lt;T&gt;(): SELECT * FROM [TableName]
/// - GetAll&lt;T&gt;(where, params): SELECT * FROM [TableName] WHERE [condition]
/// - GetFromQuery&lt;T&gt;(sql, params): Execute custom SQL returning IEnumerable&lt;T&gt;
///
/// WRITE Operations:
/// - Insert&lt;T&gt;(entity): INSERT ... OUTPUT INSERTED.Id (returns new ID)
/// - Update&lt;T&gt;(entity): UPDATE ... WHERE Id = @Id
/// - Delete&lt;T&gt;(id): DELETE FROM [TableName] WHERE Id = @id
///
/// SPECIAL Operations:
/// - Execute(sql, params): Run arbitrary SQL, return rows affected
/// - ExecuteScaler(sql, params): Run SQL returning single scalar value
///
/// Table Mapping:
/// POCOs map to tables via attributes or conventions:
/// - [Table("table_name")] attribute on class
/// - [Key] attribute on primary key property
/// - Property names map to column names (camelCase to snake_case if needed)
///
/// Example Dapper+SimpleCRUD Implementation:
/// <code>
/// public async Task&lt;T?&gt; Get&lt;T&gt;(int id)
/// {
///     using var connection = new SqlConnection(_connectionString);
///     return await connection.GetAsync&lt;T&gt;(id);
/// }
/// </code>
///
/// Example Entity Framework Implementation:
/// <code>
/// public async Task&lt;T?&gt; Get&lt;T&gt;(int id) where T : class
/// {
///     return await _context.Set&lt;T&gt;().FindAsync(id);
/// }
/// </code>
/// </remarks>
public interface IDbAccessor
{
    /// <summary>
    /// Returns a single item by id
    /// </summary>
    /// <param name="id">the unique id</param>
    /// <returns>Instance of T or null if not found</returns>
    Task<T?> Get<T>(int id);

    /// <summary>
    /// Returns a single item from a custom query
    /// </summary>
    /// <param name="condition">SQL compliant where clause</param>
    /// <param name="parameter">object parameters which map to where clause</param>
    /// <returns>Default Instance of T or the item</returns>
    Task<T?> GetSingleFromQuery<T>(string condition, object parameter);

    /// <summary>
    /// Returns a collection of items from a custom query
    /// </summary>
    /// <param name="query">SQL query</param>
    /// <param name="parameter">object parameters which map to where clause</param>
    /// <returns>IEnumerable of T</returns>
    Task<IEnumerable<T>> GetFromQuery<T>(string query, object? parameter = null);

    /// <summary>
    /// Returns all items from the table mapped to T
    /// </summary>
    /// <returns>IEnumeration of T</returns>
    Task<IEnumerable<T>> GetAll<T>();

    /// <summary>
    /// Returns all items based on a where condition and set of anonymous parameters
    /// </summary>
    /// <param name="condition">SQL compliant where clause</param>
    /// <param name="parameter">object parameters which map to where clause</param>
    /// <returns>IEnumerable of T</returns>
    Task<IEnumerable<T>> GetAll<T>(string condition, object? parameter);

    /// <summary>
    /// Inserts the new item into the database and returns its newly created id
    /// </summary>
    /// <param name="model">T instance to insert</param>
    /// <returns>Newly created id</returns>
    Task<int?> Insert<T>(T model);

    /// <summary>
    /// Inserts an item that uses an explicit/composite key (not auto-generated)
    /// </summary>
    /// <param name="model">T instance to insert</param>
    /// <returns>The provided key value</returns>
    Task<int> InsertExplicitKey<T>(T model) where T : class;

    /// <summary>
    /// Updates an existing item within the database
    /// </summary>
    /// <param name="model">T instance with updated values</param>
    /// <returns>Number of rows affected</returns>
    Task<int> Update<T>(T model);

    /// <summary>
    /// Updates an existing item that uses an explicit/composite key
    /// </summary>
    /// <param name="model">T instance with updated values</param>
    /// <returns>True on success</returns>
    Task<bool> UpdateExplicitKey<T>(T model) where T : class;

    /// <summary>
    /// Executes direct SQL commands
    /// </summary>
    /// <param name="sql">SQL statement to execute</param>
    /// <param name="parameter">Parameters for the SQL statement</param>
    /// <returns>Number of rows affected</returns>
    Task<int> Execute(string sql, object parameter);

    /// <summary>
    /// Executes SQL and returns a single scalar value
    /// </summary>
    /// <param name="sql">SQL statement with OUTPUT or SELECT returning single value</param>
    /// <param name="parameter">Parameters for the SQL statement</param>
    /// <returns>The scalar value (typically int from OUTPUT clause)</returns>
    public Task<int?> ExecuteScaler(string sql, object parameter);

    /// <summary>
    /// Deletes an existing item by its primary key id
    /// </summary>
    /// <param name="id">The unique id to find and delete</param>
    Task Delete<T>(int id);

    /// <summary>
    /// Deletes an existing item that uses an explicit/composite key
    /// </summary>
    /// <param name="entity">The entity to find and delete</param>
    Task DeleteExplicitKey<T>(T entity) where T : class;

    /// <summary>
    /// Deletes a range of items by their ids
    /// </summary>
    /// <param name="ids">IEnumerable of ids to delete</param>
    Task DeleteRange<T>(IEnumerable<int> ids);

    /// <summary>
    /// Simple query to verify database connectivity
    /// </summary>
    /// <returns>True if database is accessible</returns>
    Task<bool> CheckDatabaseConnection();
}
