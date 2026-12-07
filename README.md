# RentMTB Core – Phương
1. Install Visual Studio .NET desktop development, .NET 8 SDK, MySQL Server 8.0.16+ and Workbench.
2. Run database/schema.sql then database/seed.sql in Workbench on a clean test database.
3. Open RentMTB.sln in Visual Studio, restore NuGet, build solution.
4. Start RentMTB.Server (right click project > Debug > Start New Instance). Enter MySQL credentials in UI, Start Server.
5. Start RentMTB.Client the same way. Connect to 127.0.0.1:5000. Click PING and DB_TEST. Start a second client instance.
6. For LAN set server listen IP to 0.0.0.0 or its LAN IPv4, allow TCP 5000 only on private trusted network, connect from client using actual server IPv4. Do not expose to Internet; no TLS or production auth yet.
7. Core is a scaffold; login, role-specific functionality, booking, payment, rescue, image upload, audit, deployment are NOT implemented. MainForm menu labels are disabled until real auth integration.
8. Keep existing GitHub docs; copy these new project folders, database files (review conflicts), protocol.md/database.md, solution and merge gitignore rules. Work on feature/core-config. Do not overwrite old files without reviewing.
