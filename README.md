# Mini-Dynamo

A Dynamo-inspired distributed key-value store built from scratch using **C# and .NET 10** to explore the core engineering concepts behind highly available distributed storage systems.

The project is being developed incrementally with automated tests, focusing on **data partitioning, consistent hashing, replication, eventual consistency, fault tolerance, and distributed systems design**.

---

## Key Features

### ✅ Versioned Key-Value Storage

- Thread-safe in-memory key-value storage using `ConcurrentDictionary`
- Versioned values with stale-write prevention
- PUT and GET operations
- Tombstone-based deletion
- Concurrent write handling
- Automated unit testing with xUnit

### ✅ Consistent Hashing

- Stable SHA-256 based hashing
- Consistent hash ring
- Clockwise key-to-node routing
- Ring wraparound
- Dynamic node addition and removal
- Reduced key redistribution when cluster membership changes

### ✅ Virtual Nodes

- Configurable virtual nodes per physical node
- Improved key distribution across physical nodes
- Distribution testing across **10,000 generated keys**
- Key-movement measurement when nodes are added
- Complete virtual-node removal when physical nodes leave

---

## Architecture

```text
                       Key
                        |
                        v
                  Stable SHA-256
                        |
                        v
               Consistent Hash Ring
                        |
              +---------+---------+
              |         |         |
              v         v         v
           Node A    Node B    Node C
            / \       / \       / \
          VNodes    VNodes    VNodes
              |
              v
       Versioned Key-Value Store
```

The current architecture separates storage concerns from partitioning logic, allowing replication, quorum coordination, persistence, and failure handling to be added incrementally.

---

## Solution Structure

```text
MiniDynamo
│
├── MiniDynamo.Core
│   ├── Abstractions
│   ├── Models
│   └── Hashing
│
├── MiniDynamo.Storage
│   └── InMemory
│
└── MiniDynamo.UnitTests
    ├── Storage
    └── Hashing
```

### MiniDynamo.Core

Contains core domain models and distributed-system algorithms such as:

- Versioned values
- Storage abstractions
- Stable hashing
- Consistent hash ring
- Virtual-node routing

### MiniDynamo.Storage

Contains storage implementations.

Currently implemented:

- Thread-safe in-memory key-value store

Planned:

- Persistent append-only storage
- Recovery
- Compaction

### MiniDynamo.UnitTests

Contains automated tests for:

- Storage behavior
- Version ordering
- Concurrent writes
- Consistent hashing
- Node membership changes
- Virtual-node distribution

---

## Engineering Decisions

### Why Consistent Hashing?

A simple partitioning strategy can route keys using:

```text
hash(key) % numberOfNodes
```

This works while the number of nodes remains constant.

However, changing the cluster from:

```text
3 nodes
```

to:

```text
4 nodes
```

changes the modulo calculation and can cause a large number of keys to move to different nodes.

Mini-Dynamo uses a **consistent hash ring** so that adding or removing a node changes ownership of only part of the keyspace instead of globally remapping keys.

---

### Why Virtual Nodes?

Giving each physical node only one position on the hash ring can result in uneven data distribution.

Mini-Dynamo assigns multiple virtual positions to each physical node:

```text
Node-A#0
Node-A#1
Node-A#2
...
Node-A#99
```

The virtual positions are spread around the ring but continue to map back to the same physical node.

This improves key distribution while retaining the reduced-remapping benefits of consistent hashing.

---

### Why Stable SHA-256 Hashing?

Runtime hash functions such as `GetHashCode()` are not designed to provide stable cross-process distributed hashing.

Mini-Dynamo therefore uses **SHA-256 based hashing** to generate deterministic hash positions for keys and virtual nodes.

---

### Why Tombstones?

Immediately removing deleted values can become unsafe once replication is introduced.

For example:

```text
Node A                 Node B

DELETE key             old value
Version 5              Version 4
```

If Node B was unavailable during the deletion, the older value could later reappear during synchronization.

Mini-Dynamo therefore represents deletion using a **versioned tombstone** rather than immediately removing the record.

---

## Testing

Mini-Dynamo uses **xUnit** to verify storage and distributed-partitioning behavior.

### Storage Tests

Tests validate:

- Key/value storage and retrieval
- Newer-version replacement
- Stale-write prevention
- Tombstone deletion
- Concurrent writes

### Hashing Tests

Tests validate:

- Deterministic key routing
- Stable hashing
- Consistent hash-ring selection
- Ring wraparound
- Node addition
- Node removal
- Virtual-node creation and removal
- Key redistribution after membership changes
- Key distribution across **10,000 generated keys**

Run the complete test suite with:

```bash
dotnet test
```

---

## Current Progress

| Capability | Status |
|---|---|
| Single-node key-value store | ✅ Complete |
| Versioned values | ✅ Complete |
| Stale-write prevention | ✅ Complete |
| Tombstone deletion | ✅ Complete |
| Concurrent writes | ✅ Complete |
| Stable SHA-256 hashing | ✅ Complete |
| Consistent hash ring | ✅ Complete |
| Node addition/removal | ✅ Complete |
| Virtual nodes | ✅ Complete |
| Key-distribution testing | ✅ Complete |
| N-way replication | ⏳ Planned |
| Quorum reads/writes | ⏳ Planned |
| Vector clocks | ⏳ Planned |
| Hinted handoff | ⏳ Planned |
| Read repair | ⏳ Planned |
| Gossip membership | ⏳ Planned |
| Persistent storage | ⏳ Planned |
| Merkle-tree anti-entropy | ⏳ Planned |
| ASP.NET Core API | ⏳ Planned |

---

## Roadmap

### Phase 1: Storage Foundation ✅

- [x] Single-node key-value storage
- [x] Versioned values
- [x] Stale-write prevention
- [x] Tombstone deletion
- [x] Concurrent write handling

### Phase 2: Data Partitioning ✅

- [x] Stable SHA-256 hashing
- [x] Modulo-hashing comparison
- [x] Consistent hash ring
- [x] Clockwise node lookup
- [x] Ring wraparound
- [x] Dynamic node addition/removal
- [x] Virtual nodes
- [x] Key-distribution measurement
- [x] Redistribution testing

### Phase 3: Replication & Consistency

- [ ] Preference lists
- [ ] N-way replication
- [ ] Configurable N/R/W quorums
- [ ] Quorum reads
- [ ] Quorum writes
- [ ] Vector clocks
- [ ] Concurrent-version detection
- [ ] Conflict resolution
- [ ] Read repair

### Phase 4: Fault Tolerance

- [ ] Node failure simulation
- [ ] Sloppy quorum
- [ ] Hinted handoff
- [ ] Replica recovery
- [ ] Network partition simulation
- [ ] Gossip-based membership

### Phase 5: Persistence & Anti-Entropy

- [ ] Append-only storage
- [ ] Startup recovery
- [ ] Tombstone management
- [ ] Segment compaction
- [ ] Merkle-tree anti-entropy

### Phase 6: API & Verification

- [ ] ASP.NET Core API
- [ ] Multi-node cluster simulator
- [ ] Integration tests
- [ ] Deterministic fault scenarios
- [ ] Performance benchmarks
- [ ] Architecture documentation

### Replication & Consistency

- [x] Preference lists
- [x] N-way replication
- [x] Write quorum
- [ ] Read quorum
- [ ] Vector clocks
- [ ] Conflict resolution
- [ ] Read repair

### Fault Tolerance

- [x] Basic node failure simulation
- [ ] Sloppy quorum
- [ ] Hinted handoff
- [ ] Replica recovery
- [ ] Network partition simulation
- [ ] Gossip-based membership
- [ ] 
---

## Tech Stack

| Area | Technology |
|---|---|
| Language | C# |
| Runtime | .NET 8 |
| Testing | xUnit |
| Concurrency | ConcurrentDictionary |
| Hashing | SHA-256 |
| Architecture | Distributed Key-Value Store |

---

## Target Architecture

The project will progressively evolve toward:

```text
                         Client
                           |
                           v
                   Request Coordinator
                           |
                           v
                  Consistent Hash Ring
                           |
                  Preference List
                           |
              +------------+------------+
              |            |            |
              v            v            v
           Node A       Node B       Node C
           Replica      Replica      Replica
              |            |            |
              +------ N/R/W Quorum -----+
                           |
                    Version Resolution
                           |
              +------------+------------+
              |                         |
              v                         v
        Hinted Handoff              Read Repair
              |                         |
              +------------+------------+
                           |
                           v
                  Persistent Storage
```

> The target architecture represents the project roadmap. Components not identified as complete above are not yet implemented.

---

## Learning Objectives

Mini-Dynamo is intentionally built from first principles rather than relying on an existing distributed database.

The project is designed to develop hands-on understanding of:

- Distributed data partitioning
- Consistent hashing
- Virtual nodes
- Replication
- Quorum-based reads and writes
- Eventual consistency
- Causal versioning
- Conflict resolution
- Fault tolerance
- Failure recovery
- Distributed membership
- Anti-entropy synchronization

Each capability is implemented and tested independently before being integrated into the larger cluster.

---

## Running Locally

### Prerequisites

- .NET 10 SDK
- Visual Studio 2022 or another .NET-compatible IDE

### Clone the Repository

```bash
git clone <https://github.com/KathirMathiyon/Mini-Dynamo-dotnet>
cd MiniDynamo
```

### Build

```bash
dotnet build
```

### Run Tests

```bash
dotnet test
```

---

## Project Status

**Active Development**

Current milestone:

```text
Single-Node Storage         ✅
        ↓
Consistent Hashing         ✅
        ↓
Virtual Nodes              ✅
        ↓
Replication                ⏳ NEXT
        ↓
Quorum Reads/Writes
        ↓
Vector Clocks
        ↓
Failure Handling
        ↓
Persistent Distributed Store
```

The next implementation milestone is **N-way replication and replica preference lists**.
