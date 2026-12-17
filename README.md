# HostelManager — Multi-Owner Hostel Management System

A beginner-friendly, SaaS-style **ASP.NET Core MVC** web application for managing hostels, rooms, beds, students, UPI payment proof verification, and automated daily payment reminders. Multiple hostel owners can register on the same site and manage unlimited hostels with strict per-owner data isolation.

---

## Key Features

### Owner Side
- **Public Owner Registration & Profile:** Owners register with their name, email, password, and personal **UPI ID**, and can update their display name or UPI ID anytime (`OwnerProfileController`).
- **Unlimited Hostels:** Create, edit, and delete any number of hostels (`HostelController`), with live room, bed, and active-student counts calculated via `Count()`.
- **Rooms & Beds:** Create rooms with auto-generated beds (`Bed 1` to `Bed N`) and an optional room photo (`RoomController`), view a **Room Details** page with live Total / Filled / Empty bed counts, and add or remove beds (`BedController`). Filled beds and parents with child records are protected from deletion.
- **Student Management:** Assign students to free beds (`Hostel - Room - Bed`), auto-create their `Student` login account, set `NextDueDate` automatically (`JoinDate + 1 month`), edit due dates or move beds, reset student passwords, or **Mark as Left** (frees the bed while keeping history) (`StudentController`).
- **Owner Dashboard:** View per-hostel occupancy summaries, pending payment count, and a hostel-filterable table of active students who are due tomorrow, due today, or overdue (`DashboardController`).

### Student Side
- **My Dashboard:** Students log in with the credentials created by their owner to see only their own hostel, room, bed, monthly fee, next due date, and a live status banner (**All paid up**, **Due tomorrow**, **Due today**, or **Overdue by N days**). Students who have left see a clear notice with no payment options.
- **UPI Payment Requests & History:** View the owner's UPI ID, select 1–12 months (including advance payments), upload a `.jpg`/`.jpeg`/`.png` screenshot (max 5 MB), and track `Pending`, `Approved`, or `Rejected` requests (`PaymentController`).

### Payments & Billing Rules
- **No Payment Gateway Required:** Students pay via their own UPI app and upload proof.
- **Server-Side Totals:** `AmountPaid` is always calculated on the server (`MonthlyFee × MonthsPaid`).
- **Idempotent Approval:** Only `Pending` payments can be approved or rejected. Approving a payment advances `NextDueDate` from the **old due date** via `BillingRules.AddPeriods`—late payments never shift the billing cycle.

### Automated Daily Email Reminders
- **Hourly Background Job (`ReminderService`):** Wakes up every hour and runs `ReminderRunner` after the configured `ReminderTime` (default `08:00` in `appsettings.json`).
- **Smart Notifications:** Sends individual reminders to active students (`DayBefore`, `DueToday`, `Overdue`) and **one isolated daily summary email per owner** listing only their own students.
- **No Duplicates:** Every sent email is recorded in `ReminderLogs` so reminders are never sent twice on the same day.
- **Console Fallback:** If SMTP settings are not configured in User Secrets, emails are written to the terminal console log for easy local testing.
- **Test Trigger:** Owners have a **Reminders → Run Reminders Now** page (`ReminderController`) to test today's reminders for their own hostels.

### Security & Multi-Owner Isolation
- **Role-Based Access:** Separate `Owner` and `Student` roles enforced with `[Authorize(Roles = "...")]` and a site-wide `FallbackPolicy` requiring login.
- **Strict Ownership Filtering:** Every owner query filters by the logged-in user's Id (`ClaimTypes.NameIdentifier`); accessing another owner's hostel, room, bed, student, or payment returns `404 NotFound()`.
- **Private Screenshots:** Payment screenshots are saved in `PrivateUploads/payments` (outside `wwwroot` and ignored by Git) and served only through `PaymentController.Screenshot(id)` to the payment's student or hostel owner.
- **CSRF Protection:** All `POST` forms are protected with `[ValidateAntiForgeryToken]`.

---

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
│   ├── Controllers/        # Account, Dashboard, OwnerProfile, Hostel, Room, Bed, Student, Payment, Reminder
│   ├── Data/               # HostelDbContext, DbSeeder (seeds Owner & Student roles)
│   ├── Migrations/         # EF Core database migrations
│   ├── Models/             # Domain models, PaymentStatus enum, and ViewModels
│   ├── Services/           # BillingRules, EmailSender, ReminderRunner, ReminderService
│   ├── Views/              # Razor views for Owner, Student, and Account flows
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
