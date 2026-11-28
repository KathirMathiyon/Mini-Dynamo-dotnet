# Mini-Dynamo

A simplified Amazon Dynamo-inspired distributed key-value store built in C# and .NET for learning distributed systems concepts.

## Current Status

## Single-Node Key-Value Store ✅

Implemented:

- In-memory key-value storage
- Versioned values
- PUT and GET operations
- Stale-write prevention
- Tombstone-based deletion
- Thread-safe storage using ConcurrentDictionary
- Concurrent write handling
- xUnit tests

## Consistent Hashing ✅

Implemented consistent hashing to distribute keys across cluster nodes while
minimizing key movement when nodes join or leave.

Virtual nodes are used to improve key distribution across physical nodes.

### Concepts implemented

- Stable SHA-256 hashing
- Modulo hashing comparison
- Consistent hash ring
- Clockwise node lookup
- Ring wraparound
- Node addition and removal
- Virtual nodes
- Key distribution measurement
- Redistribution testing

## Current Architecture

MiniDynamo
├── MiniDynamo.Core
├── MiniDynamo.Storage
└── MiniDynamo.UnitTests

## Tests

5 tests currently validate:

1. Store and retrieve values
2. Newer versions replace older versions
3. Older versions cannot overwrite newer versions
4. Delete creates a tombstone
5. Concurrent writes retain the highest version

## Roadmap

- [x] Single-node key-value store
- [x] Versioned values
- [x] Tombstone deletion
- [x] Concurrent writes
- [x] Stable hashing
- [x] Consistent hashing
- [x] Node addition/removal
- [x] Virtual nodes
- [x] Key distribution testing
- [ ] Replication
- [ ] Quorum reads/writes
- [ ] Vector clocks
- [ ] Conflict resolution
- [ ] Hinted handoff
- [ ] Read repair
- [ ] Gossip membership
- [ ] Persistent storage
- [ ] Merkle-tree anti-entropy
- [ ] ASP.NET Core API

## Tech Stack

- C#
- .NET 8
- xUnit
- ConcurrentDictionary

## Learning Goal

Build a Dynamo-inspired distributed key-value store from first principles while learning partitioning, replication, eventual consistency, fault tolerance, and distributed systems design.
