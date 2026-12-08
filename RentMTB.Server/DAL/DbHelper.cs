using RentMTB.Server.Monitoring;
using MySqlConnector;
namespace RentMTB.Server.DAL;
public sealed class DbHelper(string connectionString) {
 public async Task<MySqlConnection> OpenAsync(CancellationToken ct = default) {
  var connection = new MySqlConnection(connectionString);
  try { await connection.OpenAsync(ct); DbAudit.Event("Connection opened"); return connection; } catch(Exception ex) { DbAudit.Failure("Open failed: "+ex.GetType().Name); await connection.DisposeAsync(); throw; }
 }
 public async Task<int> TestAsync(CancellationToken ct = default) {
  await using var connection = await OpenAsync(ct);
  await using var command = new MySqlCommand("SELECT COUNT(*) FROM vehicle_categories",connection);
  return Convert.ToInt32(await DbAudit.Scalar(command,ct));
 }
}
