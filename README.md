# 🛡️ JSopX.Vpn

**Free. Open. Private.** A cross-platform VPN client built with .NET 10, MAUI Blazor Hybrid, and WireGuard.

> Part of the **Jason Silvestri Open Project EXperiences (JSopX)** ecosystem.

---

## Overview

JSopX.Vpn is a free, open VPN solution designed to prove that "free" doesn't have to mean "bait-and-switch." It uses the WireGuard protocol for fast, modern, cryptographically sound VPN tunneling, wrapped in a clean Blazor-based UI that runs as both a native Windows desktop app (MAUI) and a web application.

## Solution Architecture

```
JSopX.Vpn/
├── JSopX.Vpn/                    # 🖥️  MAUI Blazor Hybrid (Windows desktop client)
├── JSopX.Vpn.Web/                # 🌐  Blazor Server Web App (Auto render mode host)
├── JSopX.Vpn.Web.Client/         # 🔄  Blazor WebAssembly (Auto render mode client)
├── JSopX.Vpn.Shared/             # 📦  Shared Razor Class Library (UI + services)
├── JSopX.Vpn.Api/                # ⚡  ASP.NET Core API (server management)
├── JSopX.Vpn.Core/               # 🔧  Core logic (WireGuard, tunnel abstractions)
└── JSopX.Vpn.sln
```

### Project Responsibilities

| Project | Role | Key Tech |
|---|---|---|
| **JSopX.Vpn** | Native Windows desktop app | .NET MAUI Blazor Hybrid |
| **JSopX.Vpn.Web** | Web app host (Server + WASM) | Blazor Auto render mode |
| **JSopX.Vpn.Web.Client** | WASM client for Auto mode | Blazor WebAssembly |
| **JSopX.Vpn.Shared** | Shared UI components & services | Razor Class Library |
| **JSopX.Vpn.Api** | Server management REST API | ASP.NET Core, EF Core, SQLite |
| **JSopX.Vpn.Core** | WireGuard tunnel management | .NET 10, Process interop |

## Prerequisites

- **Visual Studio 2026** (17.14+) with:
  - .NET MAUI workload
  - ASP.NET and web development workload
- **.NET 10 SDK**
- **WireGuard** — [Download from wireguard.com](https://www.wireguard.com/install/)
  - The app detects WireGuard installation and shows a banner if not found

## Getting Started

### 1. Clone and Open

```bash
git clone <repo-url>
cd JSopX.Vpn
start JSopX.Vpn.sln
```

### 2. Set Startup Projects

For the full experience, configure multiple startup projects in Visual Studio:

- **JSopX.Vpn** (MAUI) — the desktop client
- **JSopX.Vpn.Api** — the server management API

Or for web-only development:
- **JSopX.Vpn.Web** — the Blazor web app

### 3. Run

Press F5. The MAUI app launches as a native Windows window (480×800) with the VPN dashboard. The API serves at `https://localhost:7280` with Swagger UI.

### 4. Install WireGuard

For actual VPN tunnel connections, install WireGuard from [wireguard.com](https://www.wireguard.com/install/). The app works in "UI preview" mode without it.

## Current Status (Phase 1 — Proof of Concept)

- ✅ Full solution structure with 4-corner architecture
- ✅ WireGuard key generation (Curve25519 key pairs)
- ✅ WireGuard tunnel manager (connect/disconnect via CLI)
- ✅ Server management API with EF Core + SQLite
- ✅ Peer registration with IP allocation
- ✅ Shared VPN Dashboard UI component
- ✅ Connection state management with real-time stats
- ✅ Mock API client for local testing
- ✅ MAUI desktop + Blazor web app targets
- 🔲 Real Curve25519 via NSec/libsodium (currently placeholder)
- 🔲 Azure deployment
- 🔲 Authentication / user accounts
- 🔲 Kill switch
- 🔲 Mobile targets (iOS/Android)

## Key Design Decisions

**WireGuard over OpenVPN**: WireGuard is faster, simpler, and has a much smaller attack surface. It uses state-of-the-art cryptography (Curve25519, ChaCha20, Poly1305) and the entire protocol is ~4,000 lines of code.

**Mock-first development**: The `MockVpnApiClient` lets you develop and test the full UI flow without running the API or having WireGuard installed. Swap to `HttpVpnApiClient` when ready.

**Auto render mode**: The Blazor Web App uses Auto (Server + WebAssembly) mode, so it renders server-side initially for fast load, then switches to WASM for reduced server load.

## Tech Stack

- .NET 10 / ASP.NET Core 10
- .NET MAUI Blazor Hybrid
- Blazor Server + WebAssembly (Auto)
- WireGuard protocol
- Entity Framework Core 10 + SQLite
- Swagger / OpenAPI

## License

MIT — because "free" means free.

---

*JSopX.Vpn — Jason Silvestri Open Project EXperiences*
