<img width="1309" height="2268" alt="image" src="https://github.com/user-attachments/assets/e15e6551-43c9-493b-b86f-fc5c1960fc39" />Mini-Dynamo
A simplified Amazon Dynamo-inspired distributed key-value store built in C# and .NET for learning distributed systems concepts.

Current Status
Single-Node Key-Value Store ✅
Implemented:

In-memory key-value storage
Versioned values
PUT and GET operations
Stale-write prevention
Tombstone-based deletion
Thread-safe storage using ConcurrentDictionary
Concurrent write handling
xUnit tests
Current Architecture
MiniDynamo ├── MiniDynamo.Core ├── MiniDynamo.Storage └── MiniDynamo.UnitTests

Tests
5 tests currently validate:

Store and retrieve values
Newer versions replace older versions
Older versions cannot overwrite newer versions
Delete creates a tombstone
Concurrent writes retain the highest version
Roadmap
Single-node key-value store
Consistent hashing
Virtual nodes
Replication
Quorum reads/writes
Vector clocks
Conflict resolution
Hinted handoff
Read repair
Gossip membership
Persistent storage
Merkle-tree anti-entropy
ASP.NET Core API
Tech Stack
C#
.NET 8
xUnit
ConcurrentDictionary
Goal
Build a Dynamo-inspired distributed key-value store from first principles while learning partitioning, replication, eventual consistency, fault tolerance, and distributed systems design.
