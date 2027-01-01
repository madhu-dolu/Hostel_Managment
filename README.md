# HostelManager — Multi-Owner Hostel Management System

 SaaS-style **ASP.NET Core MVC** web application for managing hostels, rooms, beds, residents (`ResidentProfile` + `HostelMembership`), invitations, UPI payment proof verification, and automated daily payment reminders. Multiple hostel owners can register on the same site and manage unlimited hostels with strict per-owner data isolation.

> **Canonical Naming Rule:** `Resident` is the canonical term for a hostel occupant. `Student` is a legacy entity name and must not be introduced into new application functionality. `Student` and `Resident` must never be implemented as separate account or profile systems.

---

## Key Features

### Owner Side
- **Public Owner Registration & Profile:** Owners register with their name, email, password.
- **Public Browse & Photo Sliders:** Guests can browse hostels with multi-photo sliders and search by name or address (`Home/Hostels`), and log in to view sharing options, starting rents, and WhatsApp contact (`Home/Details`) while keeping vacancy counts private to each hostel's owner.
- **Unlimited Hostels:** Create, edit, and delete any number of hostels (`HostelController`), with live room, bed, and active-resident counts calculated via `Count()`.
- **Resident Invitations & Memberships:** Invite residents with cascading Hostel → Room → Bed selection, QR/token links, and manage active/vacated stays, 30-day rent due dates, and bed transfers (`InvitationController`, `MembershipController`; `/Student` redirects to `/Membership` for backward compatibility).
- **Owner Dashboard:** View per-hostel occupancy summaries, pending payment count, and a hostel-filterable table of active residents who are due tomorrow, due today, or overdue (`DashboardController`).
- **Shared Role-Aware Footer & FAQ:** One shared `_Footer.cshtml` partial renders on every page with role-specific quick links (Visitor, Resident, Owner), sticky bottom layout, and a public `/Home/Faq` placeholder (`Home/Privacy` also linked).
- **Complaints & Feedback Management:** Review resident complaints filtered by status, reply and update status (`Open`, `InProgress`, `Resolved`), and moderate hostel feedback with soft-delete removal (`ComplaintController`, `FeedbackController`).

### Resident Side
- **Resident Dashboard & Profile:** Residents register permanently (`Account/RegisterResident`), accept invitations (`Invitation/MyInvitations`), and view their active stay, room, bed, monthly fee, 30-day next due date, and status banner (`ResidentController`).
- **Complaints & Feedback:** Active residents can post complaints (max 5 `Open` at once) and submit 1–5 star feedback once every 15 days; history stays visible even after vacating or owner moderation.

## Tech Stack

- **Framework:** .NET 10 / ASP.NET Core MVC (Razor Views + Bootstrap)
- **ORM:** Entity Framework Core 10 (Code First + Migrations)
- **Database:** SQL Server LocalDB (`MSSQLLocalDB`)
- **Authentication & Roles:** ASP.NET Core Identity (`IdentityDbContext`)
- **Email:** MailKit (`SmtpClient` + `MimeMessage`)

---

## Project Structure

```text
Hostel_Managment/
├── HostelManager/
│   ├── Controllers/        # Account, Dashboard, OwnerProfile, Hostel, Room, Bed, Membership, Invitation, Resident, Payment, Reminder
│   ├── Data/               # HostelDbContext, DbSeeder (seeds Owner & Resident roles)
│   ├── Migrations/         # EF Core database migrations (historical Student migrations preserved; ConsolidateStudentToResident migrates forward)
│   ├── Models/             # Domain models (ResidentProfile, HostelMembership, ResidentInvitation, etc.) and ViewModels
│   ├── Services/           # BillingRules, EmailSender, InvitationTokenHelper, ReminderRunner, ReminderService
│   ├── Views/              # Razor views for Owner, Resident, Membership, Invitation, and Account flows
│   ├── wwwroot/            # Static assets and uploaded room photos (uploads/rooms)
│   ├── PrivateUploads/     # Private payment screenshots (outside wwwroot, git-ignored)
│   ├── appsettings.json    # LocalDB connection string and ReminderTime
│   └── Program.cs          # DI, Identity, authorization fallback policy, hosted service
├── PROJECT_RULES.md        # Full specification and business rules
└── .gitignore
```

---

## Running Locally

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (`MSSQLLocalDB`, included with Visual Studio / SQL Server Express LocalDB)
- EF Core CLI tool (if not already installed):
  ```powershell
  dotnet tool install --global dotnet-ef
  ```

### 1. Clone the repository
```powershell
git clone https://github.com/madhu-dolu/Hostel_Managment.git
cd Hostel_Managment
```

### 2. Create the database
Apply all EF Core migrations to create `HostelManagerDb` in LocalDB:
```powershell
dotnet ef database update --project HostelManager
```

### 3. (Optional) Configure SMTP with User Secrets
You can skip this step for local testing—if SMTP is not configured, `EmailSender` logs all reminder emails to the terminal console.

To send real emails (for example, using a Gmail App Password):
```powershell
cd HostelManager
dotnet user-secrets init
dotnet user-secrets set "Email:SmtpHost" "smtp.gmail.com"
dotnet user-secrets set "Email:SmtpPort" "587"
dotnet user-secrets set "Email:SmtpUser" "your-email@gmail.com"
dotnet user-secrets set "Email:SmtpPassword" "your-16-char-app-password"
dotnet user-secrets set "Email:FromEmail" "your-email@gmail.com"
cd ..
```

### 4. Run the application
```powershell
dotnet run --project HostelManager --launch-profile https
```

Open the `https://localhost:...` URL printed in the terminal, click **Register here** to create your first Owner account, and start adding hostels, rooms, beds, and students.

---

## Configuration

Keep secrets and passwords out of Git.

- **Local development (User Secrets):** Store your Google sign-in keys outside the repository using `dotnet user-secrets` from inside the `HostelManager` folder:
  ```powershell
  cd HostelManager
  dotnet user-secrets set "Authentication:Google:ClientId" "YOUR-LOCAL-CLIENT-ID"
  dotnet user-secrets set "Authentication:Google:ClientSecret" "YOUR-LOCAL-CLIENT-SECRET"
  cd ..
  ```
- **Live / Production:** Copy `HostelManager/appsettings.Production.example.json` to `HostelManager/appsettings.Production.json`, replace the placeholder values with your real database connection string and Google OAuth credentials, and **never commit** `appsettings.Production.json`. (It is ignored by `.gitignore`.)
- **Rule:** Never put a password, API key, or secret in `appsettings.json` or `appsettings.Development.json` — those files are tracked by Git.

---

## Testing

Every feature follows **Rule T1** in [PROJECT_RULES.md](file:///d:/Hostel_Managment/PROJECT_RULES.md):
- **Build & Migration Verification:** Run `dotnet build` (0 errors) and `dotnet ef database update --project HostelManager` against LocalDB (`HostelManagerDb`).
- **Manual Feature Verification:** Verify happy paths, field validation, role authorization (`Guest`, `Resident`, `Owner`), multi-owner data isolation (`404 NotFound()` across owners), business/time rules (e.g., 5-open-complaint limit, 15-day feedback cooldown using SQL `UPDATE` backdating), XSS HTML encoding, LocalDB table checks, regression flows, mobile layout, keyboard accessibility (`Tab`/`Enter` focus), sticky footer positioning, and empty/error states.
