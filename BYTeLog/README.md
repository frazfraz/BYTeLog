# BYTeLog - BYTe Membership and Fee Tracker

A comprehensive Windows Forms desktop application for the Bachelor of Science in Information Technology Students (BYTe) organization at Benguet State University, La Trinidad, Benguet.

## Overview

BYTeLog is a private, officer-operated desktop tool designed for internal management of:
- Student membership tracking
- Fee collection and payment recording
- Event/activity attendance management
- Penalty fee assessment and tracking
- End-of-term academic clearance generation

## Technology Stack

### Core Framework
- **.NET 8.0** (LTS) with Windows Forms
- **C# 12**

### UI Libraries (Free/Open-Source)
- **MaterialSkin 2** - Google Material Design controls
- **FontAwesome.Sharp** - Icon font rendering
- **ReaLTaiizor** - Modern flat controls and themes

### Data Access
- **MySQL Connector/NET** - Database connectivity
- **Dapper** - Lightweight ORM for SQL-to-object mapping

### Reporting & Visualization
- **QuestPDF** - PDF document generation
- **LiveCharts2** - Dashboard charts and analytics

### Security & Utilities
- **BCrypt.Net-Next** - Password hashing
- **Serilog** - Structured logging

## Project Structure

```
BYTeLog/
├── Core/
│   ├── Database/          # DbContext, connection management
│   ├── Models/            # POCO classes matching database tables
│   ├── Services/          # Business logic layer
│   ├── Repositories/      # Data access layer
│   └── Security/          # RBAC, authentication, password helpers
├── UI/
│   ├── Forms/             # Main forms (Login, MainShell, Dialogs)
│   ├── Views/             # UserControl panels for each module
│   ├── Components/        # Reusable custom controls
│   └── Theme/             # Color constants, fonts, theme config
├── Reports/               # PDF templates
└── Resources/             # Fonts, icons, assets
```

## Features

### Authentication & Security
- Username/password login with account lockout after 5 failed attempts
- Recovery PIN system for password reset
- Role-Based Access Control (RBAC) with committee scoping
- BCrypt password hashing
- Audit logging for all significant actions

### Modules

#### Dashboard
- KPI cards showing active members, compliance rate, pending penalties, upcoming activities
- Membership status distribution chart
- Penalty status breakdown chart
- Recent payments feed

#### Student Management
- Full CRUD operations for student records
- Search and filter by year level, section, status
- Student profile panel with membership and attendance history
- Archive/restore functionality

#### Officer Management
- Manage officer positions per committee per term
- Position assignment with date ranges
- One officer record per student per term enforcement

#### Activity Management
- Create and manage organization events
- Short and Long duration activities
- Time-based checkpoints within activities
- Card and table view options

#### Attendance Tracking
- Record attendance per checkpoint
- Quick mark mode for bulk operations
- Manual timestamp override
- Auto-generate penalties for absentees (Long activities)

#### Membership Management
- Membership policies per term
- Track balance paid and remaining
- Status badges (Pending/Active/Inactive)
- Compliance reporting

#### Penalty Management
- Penalty policies by role and duration
- Individual penalty records
- Payment recording against penalties
- Excuse with reason tracking
- Bulk penalty import from attendance

#### Payment Processing
- Unified payment transactions view
- Record payments for memberships or penalties
- Digital/Cash payment methods
- PDF receipt generation
- Collector tracking

#### Clearance Generation
- End-of-term clearance evaluation
- Membership and penalty compliance checks
- Override capability with audit trail
- PDF certificate export

#### Archive
- Soft-delete student records
- Reason tracking (Transferred, Shifted, Withdrawn, Graduated)
- Expiration tracking
- Restore functionality

#### Settings (Admin Only)
- Term management
- Roles and permissions
- Committee management
- User account administration
- System preferences

## Visual Design

### Color Palette
- **Primary:** Deep Blue (#0D47A1)
- **Accent:** Electric Cyan (#00B0FF)
- **Sidebar:** Dark Navy (#1A1D2E)
- **Success:** Green (#4CAF50)
- **Warning:** Amber (#FFC107)
- **Danger:** Red (#EF5350)

### Typography
- **Headers:** Montserrat Bold
- **Body:** Nunito Regular/SemiBold
- **Monospace:** JetBrains Mono (for IDs, codes)

## Database Schema

The application uses MySQL with the following main tables:
- STUDENT, USER, ROLE, PERMISSION, ROLE_PERMISSION
- TERM, COMMITTEE, OFFICER
- ACTIVITY, CHECKPOINT, ATTENDANCE
- MEMBERSHIP_POLICY, MEMBERSHIP, MEMBERSHIP_PAYMENT
- PENALTY_POLICY, PENALTY, PENALTY_PAYMENT
- PAYMENT, CLEARANCE, ARCHIVE
- AUDIT_LOG, NOTIFICATION, APP_SETTING

## Installation

### Prerequisites
- Windows 10/11
- .NET 8.0 Runtime (bundled with installer)
- MySQL Server (local or network)

### Build from Source
```bash
dotnet restore
dotnet publish -c Release -r win-x64 --self-contained
```

### Database Setup
1. Create MySQL database: `CREATE DATABASE bytelog_db;`
2. Run schema migration scripts (provided separately)
3. Configure connection string in Settings or via encrypted config file

## Deployment

Packaged with Inno Setup as a single executable installer. Self-contained deployment includes the .NET runtime, requiring no prerequisites on target machines.

## License

Proprietary - For BYTe Organization internal use only.

---

*Built with ❤️ for the BYTe Community*
