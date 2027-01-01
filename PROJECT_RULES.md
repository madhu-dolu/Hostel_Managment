# Hostel Management System: Rules and Agent Prompts (Version 2: Multi-Owner)

A complete specification and step-by-step prompt guide for building the project with an AI coding agent (vibe coding).

**Version 2 change:** the system now supports **many hostel owners and unlimited hostels**. Any hostel owner can register, create as many hostels as they want, and manage only their own hostels. (This is a SaaS-style design: one website, many owners.)

## 0. Rename rule: "Student" is now "Resident"

- **Permanent rule:** `Resident` is the canonical term for a hostel occupant. `Student` is a legacy entity name and must not be introduced into new application functionality. `Student` and `Resident` must never be implemented as separate account or profile systems.
- Use "Resident" everywhere "Student" was used: classes, files, folders, properties, variables, routes, view text, the login role and database names (`ResidentProfile` for the person, `HostelMembership` for their stay).
- Keep all existing data. Historical migration files (`20261217115028_AddStudent` through `20261225134337_AddMembershipNextDueDate`) retain `Student` for migration history integrity; forward migration `ConsolidateStudentToResident` migrates roles, backfills `ResidentProfiles`/`HostelMemberships`/`Payments`/`ReminderLogs`, and archives `Students` as `LegacyResidents`.
- Backward-compatible route alias: `/Student` and `/Student/Index` redirect to `/Membership` (`MembershipController.LegacyStudentRedirect`).

## 1. How to use this document

1. Create the project folder. Save this whole document inside it as a file named `PROJECT_RULES.md`.
2. Open your AI coding agent (for example Antigravity, Claude Code, Cursor) in that folder.
3. Paste the **Master Prompt** (Section 3) first.
4. Paste the **Phase prompts** (Section 14) one at a time, in order. Never give two phases in one message.
5. After each phase, run the project (F5) and do the **Test checklist** of that phase. Move on only when every test passes.
6. Save your work with Git after every phase (`git add .` then `git commit -m "Phase 1 done"`). If the agent breaks something, you can go back.
7. If an error appears, use the **Fix prompt** (Section 15). If you do not understand some code, use the **Explain prompt**.

**Golden rule:** small steps, test, then continue. Most vibe-coding failures happen when many features are requested at once.

## 2. Project summary

Any hostel owner can register on the website. Each owner can create **any number of hostels** (one, two, ten, there is no limit and no predefined hostel). Each owner sees and manages **only their own hostels**. The website must:

- Let an owner register, log in, and create their hostels, rooms and beds.
- Store residents (which resident sleeps on which bed) for each hostel.
- Let each owner see who has paid and whose payment is pending, **for their own hostels only**.
- Let each resident log in, see their own room, bed and due date, and send a payment request with a screenshot.
- Let the owner check the money on his own mobile, then Approve or Reject the request.
- Move the due date forward on approval. Send reminders to the resident and the owner: one day before the due date, and every day after it until payment is approved.

The website does **not** process money. Residents pay in their own UPI app. The website only shows the owner's UPI ID and collects proof (a screenshot).

## 3. Master Prompt (paste this first)

```
You are my coding teacher and developer. I am a complete beginner learning C#, ASP.NET Core MVC, Entity Framework Core and SQL Server.

Read the file PROJECT_RULES.md fully before doing anything. It is the single source of truth. Follow every rule in it. If something is missing or two rules conflict, STOP and ask me. Do not guess and do not invent features.

Working rules:
1. Work on ONE phase at a time. I will tell you which phase. Do nothing from later phases.
2. Before writing code for a phase, tell me in simple words what you will build and which files you will create or change.
3. Use beginner-friendly code only (see Section 4 of PROJECT_RULES.md).
4. After the code, explain every new file and every important line in simple English, as a tutor sitting next to a student.
5. Give me the exact commands to run (migrations, run the app) and what result I should see.
6. End every phase with the Test checklist from PROJECT_RULES.md and tell me how to test each item.
7. Never delete or rewrite working code from earlier phases unless the phase requires it, and tell me if you do.
8. This is a MULTI-OWNER system. Every query must respect the data isolation rules (BR18 to BR24). Never assume there is only one owner or only two hostels.

Reply 'Ready' and wait for Phase 0.
```

## 4. Coding and teaching rules (the agent must follow these)

| # | Rule |
|---|------|
| 4.1 | Beginner code only: classes, properties, methods, `if/else`, `foreach`, `List<T>`, simple LINQ (`Where`, `FirstOrDefault`, `Count`, `Any`, `ToList`, `OrderBy`), simple EF Core queries. |
| 4.2 | No Repository pattern, no Unit of Work, no AutoMapper, no MediatR, no generic base classes, no CQRS, no microservices, **no EF Core global query filters** (write the `Where` for the owner explicitly, so a beginner can see it). |
| 4.3 | Use synchronous EF Core calls (`ToList()`, `FirstOrDefault()`, `SaveChanges()`) for normal CRUD. Use `async` and `await` only where the framework forces it (Identity, email, background service). Explain `async/await` when first used. |
| 4.4 | Use the simple names: `Hostel`, `Room`, `Bed`, `Resident`, `Payment`, `OwnerProfile`, `ReminderLog`, `HostelDbContext`, `HostelController`, `RoomController`, `BedController`, `ResidentController`, `PaymentController`, `AccountController`, `DashboardController`. Variables: `hostel`, `hostels`, `resident`, `residents`. |
| 4.5 | Every class and every non-obvious line gets a short, simple comment in English. |
| 4.6 | Every form uses POST for create, edit and delete, with `[ValidateAntiForgeryToken]`. GET is used only to show pages. |
| 4.7 | Always check `ModelState.IsValid` before saving. Use data annotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Phone]`) on models. |
| 4.8 | Use `Include()` (and `ThenInclude()` for the next level) to load related data and explain it the first time. |
| 4.9 | Use MVC with Razor views and the Bootstrap that comes with the template. No Razor Pages, no Web API, no React or Angular. |
| 4.10 | Show friendly messages (using `TempData`) after Create, Update, Delete, Approve and Reject. Never show raw database errors to the user. |
| 4.11 | Never put passwords, email credentials or secrets in code or in files that are committed to Git. Use User Secrets (explained in Phase 8). |
| 4.12 | Explain every NuGet package: what it is, why needed, what breaks without it. |
| 4.13 | After each phase, give a short summary: the flow of data, the keywords used, and what the student (me) learned. |
| 4.14 | In every owner controller, get the logged-in owner's Id with one small private method `GetOwnerId()` (it reads `User.FindFirstValue(ClaimTypes.NameIdentifier)`). Use it in every query. Explain it the first time. |

## 5. Technology

| Item | Choice |
|------|--------|
| Language | C# |
| Framework | ASP.NET Core MVC (template: ASP.NET Core Web App (Model-View-Controller)), latest LTS .NET installed on the machine (for example .NET 8 or .NET 10) |
| Authentication at project creation | None (Identity is added by hand in Phase 1) |
| ORM | Entity Framework Core, Code First approach (models first, then migrations create the tables) |
| Database | SQL Server LocalDB, instance `MSSQLLocalDB`, database name `HostelManagerDb`, Trusted_Connection=True, TrustServerCertificate=True |
| Login | ASP.NET Core Identity with two roles: `Owner` and `Resident` |
| Email | MailKit (SMTP) |
| Daily reminders | A `BackgroundService` (hosted service) inside the same website |
| Look | Bootstrap (already in the template) |

**Version rule:** every `Microsoft.EntityFrameworkCore.*` and `Microsoft.AspNetCore.Identity.*` package must have the same major version as the .NET version of the project. Example: .NET 8 means packages `8.x.x`.

**NuGet packages by phase**

| Phase | Package |
|-------|---------|
| 0 | `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools` |
| 1 | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` |
| 8 | `MailKit` |

## 6. Business rules

| # | Rule |
|---|------|
| BR1 | **Many owners.** Any person can register as an Owner on the public Register page. There is no fixed or seeded owner. The Register page creates **only** Owner accounts. The role `Owner` is assigned by server code, never by a form field. |
| BR2 | Only the owner of a hostel creates residents for that hostel. When the owner adds a resident, the system also creates that resident's login (email + temporary password set by the owner). Residents never register themselves. |
| BR3 | A bed can hold **at most one active resident** at a time. |
| BR4 | A resident who leaves is **not deleted**. The owner clicks "Mark as left": `IsActive` becomes false and `BedId` becomes empty, so the bed is free again. `HostelId` stays, so the resident is still linked to that hostel and owner. Payment history is kept. |
| BR5 | "Number of rooms", "number of beds" and "residents currently staying" are **calculated with Count()**. They are never saved in a column. |
| BR6 | A hostel that has rooms cannot be deleted. A room that has beds cannot be deleted. A bed that has a resident cannot be deleted. A hostel that has any resident (even one who left) cannot be deleted. Show a friendly message instead. |
| BR7 | A resident can see **only their own** data. The resident is found from the logged-in user. The resident's Id is **never** taken from the URL or a form field. |
| BR8 | The due date changes in only two ways: the owner **approves** a payment, or the owner **edits it by hand**. |
| BR9 | Only a payment with status `Pending` can be approved or rejected. Once it is `Approved` or `Rejected` it can never be changed again. This stops the due date from moving twice by a double click. |
| BR10 | A resident can have only **one `Pending` request** at a time. |
| BR11 | `AmountPaid` is calculated **on the server** as `resident.MonthlyFee x MonthsPaid`. It is never taken from the form. |
| BR12 | `MonthsPaid` must be a whole number from 1 to 12. |
| BR13 | Paying late does **not** move the billing cycle (see Section 10). |
| BR14 | All dates are date-only (no time of day). Use `DateTime.Today` for today. |
| BR15 | A resident who has payments cannot be deleted. Use "Mark as left". |
| BR16 | Each owner has their **own UPI ID**, saved in their `OwnerProfile`. A resident's Payment page shows the UPI ID of the owner of **that resident's hostel**. There is no UPI ID in `appsettings.json`. |
| BR17 | Reminders go only to residents where `IsActive` is true. |
| BR18 | **Unlimited hostels.** The owner creates every hostel. No hostel is predefined or seeded. No code, seed data, text or validation may assume a fixed number of hostels (such as two). Pages and counts must work for 0, 1 or 100 hostels. |
| BR19 | **Every hostel belongs to exactly one owner** (`Hostel.OwnerId`). Rooms, beds, residents and payments belong to an owner **through their hostel**. |
| BR20 | **Data isolation (most important security rule).** An owner can see, create, edit, approve or delete data **only** for their own hostels. Every query on `Hostel`, `Room`, `Bed`, `Resident`, `Payment` and `ReminderLog` must be limited to the logged-in owner's Id. |
| BR21 | **Ids from the URL or a form are never trusted.** When an action receives an id (for example `/Room/Edit/5`), load the record together with its ownership check (for example `Rooms.Where(r => r.Hostel.OwnerId == ownerId && r.Id == id)`). If nothing is found, return `NotFound()` (404). Never reveal that the record exists for someone else. |
| BR22 | When creating a Room, Bed or Resident, the chosen `HostelId`, `RoomId` or `BedId` must be checked to belong to the logged-in owner. A form value alone is not proof. |
| BR23 | **Hostel names are unique per owner**, not globally (two different owners may both have a hostel named "Madhu"). |
| BR24 | The resident login email must be unique in the whole system, because Identity logins use the email. If an email is already used by any account, show a friendly message and ask the owner to use another email. |
| BR25 | **Each owner gets their own reminder summary**, listing only that owner's residents. An owner never receives information about another owner's residents. |
| BR26 | Whether a payment screenshot may be opened is decided by: the Owner who owns that resident's hostel, or the Resident who owns that payment. Nobody else. |
| BR27 | **Optional room photo.** A room may have an optional photo (`ImageFileName`) saved according to Section 12.8–12.10. |
| BR28 | The Create Room form asks **only** for: Room number, Number of beds, and an optional photo. Never ask for available or filled beds. |
| BR29 | **Live bed counts.** Total beds, Filled beds, and Available beds on the Room list are calculated with `Count()` (never stored in columns). On the Bed list, each bed shows as **Filled** (with the active resident's name) or **Available**. |
| BR30 | **Filled bed protection.** A filled bed (one that has an active resident) cannot be deleted. Show a friendly message instead (for example: "Cannot delete this bed because a resident is currently assigned to it."). |
| BR31 | **Room Details page.** After saving a new room, redirect to the Room Details page (`/Room/Details/{id}`). The Room Details page shows the room photo (if present), Total beds, Filled beds, and Empty beds (all calculated with `Count()`, never stored), and a table of beds with Bed number, status (**Filled** or **Empty**), and resident name. Do not add an 'Add resident' button in Phase 3 (that comes in Phase 4). |
 | | BR34 (new) | **Public browsing.** Guests can open `/Browse` (hostel cards with search). `/Browse/Details/{id}` needs login (any role). This extends the "Not logged in" row in Section 8. |
| BR35 (new) | **Vacancy privacy.** Browse pages never show vacant beds, filled beds, occupancy, bed status, room numbers or resident information, to anyone, including owners. Vacancy stays only on owner management pages. |
| BR36 (new) | **Read-only public exception.** Browse pages are the only exception to BR20 and BR21. Anyone may read a hostel's name, address, photos, each room's sharing text, price per bed and bathroom type, and the owner's display name. Never show residents, payments, beds, UPI details, email or phone. The owner's WhatsApp number appears only on Details, only to a logged-in user. |
| BR37 (new) | **Hostel photos.** Up to 6 per hostel, `.jpg`, `.jpeg`, `.png`, max 5 MB, GUID file names, saved in `wwwroot/uploads/hostels`. Only the file name is stored, in table `HostelImages` (`Id`, `FileName` 300, `HostelId`). It uses `Cascade`, as a second exception to "all Restrict". Delete the files when a photo or hostel is deleted. |
| BR38 (new) | **No ratings yet.** There is no reviews table. Cards show "New". Never show made-up ratings. |
## 7. Database design

All tables are created by EF Core migrations from the model classes. Identity creates its own tables (`AspNetUsers`, `AspNetRoles`, ...) in Phase 1.

**OwnerProfile** (one row per owner)

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| UserId | string | The Id of the owner's Identity login. Required, unique |
| DisplayName | string(100) | Required (the owner's name) |
| UpiId | string(100) | Required. Must look like `name@bank` (contains exactly one `@`) |

**Hostel**

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| OwnerId | string | The Id of the owner's Identity login. Required. Foreign key to `AspNetUsers`, `Restrict` delete |
| Name | string(100) | Required. Unique per owner (unique index on OwnerId + Name) |
| Address | string(300) | Required |
| WardenName | string(100) | Required |

Navigation: `List<Room> Rooms`, `List<Resident> Residents`.

**Room**

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| RoomNumber | string(20) | Required. Unique inside one hostel (unique index on HostelId + RoomNumber) |
| HostelId | int | Foreign key to Hostel, required |
| ImageFileName | string(300)? | Optional saved file name of the room photo |

Navigation: `Hostel Hostel`, `List<Bed> Beds`.

**Bed**

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| BedNumber | int | Required, 1 or more. Unique inside one room (unique index on RoomId + BedNumber) |
| RoomId | int | Foreign key to Room, required |

Navigation: `Room Room`, `Resident Resident` (can be empty).

**Resident**

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| HostelId | int | Foreign key to Hostel, required. The hostel the resident belongs to. Stays after the resident leaves (so the owner is always known). While the resident is active it must equal the hostel of their bed |
| Name | string(100) | Required |
| Phone | string(15) | Required |
| Email | string(150) | Required, valid email, unique in the whole system |
| JoinDate | date | Required |
| MonthlyFee | decimal(10,2) | Required, more than 0 |
| NextDueDate | date | Required. Set automatically at creation (Section 10) |
| IsActive | bool | True while the resident lives in the hostel |
| BedId | int? | Foreign key to Bed, **can be empty**. Unique index, so two residents can never share a bed |
| UserId | string? | The Id of the resident's Identity login. Empty until the login is created. Unique |

Navigation: `Hostel Hostel`, `Bed Bed`, `List<Payment> Payments`.

**Payment**

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| ResidentId | int | Foreign key to Resident, required |
| MonthsPaid | int | 1 to 12 |
| AmountPaid | decimal(10,2) | Calculated by the server (BR11) |
| RequestedOn | date | Date the resident sent the request |
| ScreenshotPath | string(300) | Saved file name of the screenshot |
| Status | enum `PaymentStatus` | `Pending = 0`, `Approved = 1`, `Rejected = 2` |
| ApprovedOn | date? | Filled only when approved |
| RejectReason | string(300)? | Filled only when rejected (optional text from the owner) |
| DueDateBefore | date? | Resident's due date just before approval (for history) |
| DueDateAfter | date? | Resident's due date just after approval (for history) |

**ReminderLog** (added in Phase 8)

| Column | Type | Rules |
|--------|------|-------|
| Id | int | Primary key |
| OwnerId | string? | Filled for the owner's daily summary (`OwnerSummary`) |
| ResidentId | int? | Filled for resident reminders |
| ReminderType | string(30) | `DayBefore`, `DueToday`, `Overdue`, `OwnerSummary` |
| ForDueDate | date? | The due date this reminder is about |
| SentOn | date | The day the reminder was sent |

**Relationships**

```
Owner (Identity login) --1 to many--> Hostel --1 to many--> Room --1 to many--> Bed --1 to 0..1--> Resident --1 to many--> Payment
                                         \--1 to many--> Resident (a resident always knows its hostel)
Owner (Identity login) --1 to 1--> OwnerProfile
```

**How ownership is found:**

```
Payment --> Resident --> Hostel --> OwnerId
Room    --> Hostel --> OwnerId
Bed     --> Room --> Hostel --> OwnerId
```

**Delete behaviour:** all relationships use `DeleteBehavior.Restrict` (the database refuses to delete a parent that still has children). The controller checks first and shows a friendly message (BR6).

## 8. Roles and screens

| Role | What they can open |
|------|--------------------|
| **Not logged in** | Only the Login page and the Owner Register page. Every other page redirects to Login. |
| **Owner** | Own Dashboard, own Profile (display name, UPI ID), own Hostels, Rooms, Beds, Residents (add, edit, mark as left, reset password), Payment requests (view screenshot, approve, reject), Pending and Overdue list, Run reminders now. **Never** another owner's data (BR20). |
| **Resident** | My Dashboard (own room, bed, monthly fee, next due date, status banner), Payment page, My payment history, Change password |

Access is enforced with `[Authorize(Roles = "Owner")]` or `[Authorize(Roles = "Resident")]` on every controller (except Account), **plus** the ownership filter in every query (BR20 and BR21). Hiding a menu link is **not** security. The controller must also check.

## 9. Payment flow

**The resident's Payment page shows three sections:**

1. **Pay now.** Shows the UPI ID of the owner of the resident's hostel (from `OwnerProfile`, BR16) and the amount for the chosen months. Nothing is saved here.
2. **Already paid? Upload a screenshot.** A form with: number of months (dropdown 1 to 12, default 1) and a screenshot file.
3. **Pay in advance.** The same months dropdown. Choosing more than 1 month is an advance payment. The total shown on screen is `MonthlyFee x months`.

Sections 2 and 3 are **one form**. The form creates one `Payment` with status `Pending`.

**Status flow**

```
Resident uploads screenshot  -->  Payment (Pending)
         |
 Owner checks the money in his own mobile
         |
   +-----+------------------+
   |                        |
Approve                   Reject (optional reason)
   |                        |
Status = Approved         Status = Rejected
NextDueDate moves ahead   NextDueDate does NOT change
```

**Approve steps (in this exact order, inside one `SaveChanges`)**

1. Load the payment with its resident and hostel, **only if the hostel's OwnerId equals the logged-in owner's Id** (BR21). If not found, return `NotFound()`.
2. If `Status` is not `Pending`, stop and show a message (BR9).
3. Set `DueDateBefore = resident.NextDueDate`.
4. Set `resident.NextDueDate = BillingRules.AddPeriods(resident.NextDueDate, payment.MonthsPaid)`.
5. Set `DueDateAfter = resident.NextDueDate`.
6. Set `Status = Approved` and `ApprovedOn = DateTime.Today`.
7. Save.

Reject follows the same step 1 and step 2, then sets `Status = Rejected` and `RejectReason`, then saves.

## 10. Due date rules

**The most important rule:** the new due date is always counted from the **old due date**. It is never counted from today or from the approval date.

```
Resident joins and pays on 10 January
   --> NextDueDate = 10 February. Reminders start on 9 February.
Resident pays late on 15 February, owner approves
   --> NextDueDate = 10 March (NOT 15 March)
Resident pays 3 months in advance when the due date is 10 March
   --> NextDueDate = 10 June
```

| Event | New NextDueDate |
|-------|-----------------|
| Owner adds a resident | `AddPeriods(JoinDate, 1)` (the first month is paid at joining) |
| Owner approves a payment | `AddPeriods(old NextDueDate, MonthsPaid)` |
| Owner edits the resident by hand | Exactly what the owner types |

**One helper only.** Create a static class `BillingRules` with one method `AddPeriods(DateTime date, int periods)`. **Every** due-date calculation in the project must call this method and nothing else. Then the rule can be changed in one place.

**DECISION NEEDED (default is already chosen):**

| Option | Code inside `AddPeriods` | Result |
|--------|--------------------------|--------|
| **A (default): calendar months** | `return date.AddMonths(periods);` | 10 Jan, 10 Feb, 10 Mar. Always the 10th. Matches your example. |
| B: exactly 30 days | `return date.AddDays(30 * periods);` | 10 Jan, 9 Feb, 11 Mar. The date drifts slowly. |

Known limit of option A: a resident who joins on the 29th, 30th or 31st may get a shorter day in some months (for example 28 Feb) and the date can stay on the lower day afterwards. The owner can fix any date by hand (the owner can always edit `NextDueDate`).

## 11. Reminder rules

Let `daysLeft = (resident.NextDueDate - DateTime.Today).Days`. Only active residents are checked (BR17). The check runs for **all owners**, but each owner's data is handled separately (BR25).

| Condition | Reminder type | Resident gets | Owner gets |
|-----------|---------------|--------------|------------|
| `daysLeft == 1` | `DayBefore` | "Your payment is due tomorrow" | Included in that owner's daily summary |
| `daysLeft == 0` | `DueToday` | "Your payment is due today" | Included in that owner's daily summary |
| `daysLeft < 0` | `Overdue` | "Your payment is pending since (date)" (every day) | Included in that owner's daily summary |
| `daysLeft > 1` | none | nothing | nothing |

When the owner approves a payment, `NextDueDate` moves forward, `daysLeft` becomes bigger than 1, and the reminders stop **by themselves**. There is no "stop" code.

**Every message must contain:** resident name, hostel name, room number, bed number, due date and amount (`MonthlyFee`).

**Each owner gets ONE email per day** (a list of only **their own** residents that need a reminder that day), sent to the owner's login email. Not one email per resident, and never a mix of different owners' residents.

**No duplicates:** before sending, the job checks `ReminderLog`. For a resident reminder it looks for the same resident, same type and today's date. For an owner summary it looks for the same `OwnerId`, type `OwnerSummary` and today's date. If a row exists it does not send again. After sending, it writes a row. This protects against double emails when the website restarts.

**When it runs:** the background service wakes up every hour. If the time is at or after the reminder time (setting `ReminderTime`, default 08:00) it runs the check. The log makes it safe to run many times a day.

**Also show it on the website:** a banner on the Resident dashboard ("Due tomorrow", "Due today", "Overdue by N days") and the Overdue list on the Owner dashboard (own residents only). These come from a live query, not from emails.

**Important to understand:** the background service only runs while the website is running. For real use the site must be hosted on a server that stays on.

## 12. Upload rules (screenshots and room photos)

| # | Rule |
|---|------|
| 12.1 | Allowed file types: `.jpg`, `.jpeg`, `.png`. Anything else is refused with a message. |
| 12.2 | Maximum size: 5 MB. |
| 12.3 | Never use the original file name. Create a new name with `Guid.NewGuid()` plus the extension. This avoids name clashes and unsafe names. |
| 12.4 | Save the file in a folder named `PrivateUploads/payments` in the project root, **outside** `wwwroot`. Files inside `wwwroot` are public to anyone who knows the link. Payment screenshots are private. |
| 12.5 | Store only the new file name in `Payment.ScreenshotPath`. Never store the image inside the database. |
| 12.6 | Show the image through a controller action `PaymentController.Screenshot(id)` that returns the file. This action follows BR26: the Owner of that resident's hostel, or the Resident who owns that payment. Everyone else gets 404. |
| 12.7 | Add `PrivateUploads/` to `.gitignore`. |
| 12.8 | **Room photos are optional.** Allowed file types are `.jpg`, `.jpeg`, `.png`, max size 5 MB (same validation as 12.1 and 12.2). |
| 12.9 | Save room photos in `wwwroot/uploads/rooms` using a `Guid.NewGuid()` + extension file name. Store only the new file name in `Room.ImageFileName` (never store the image inside the database). |
| 12.10 | When a room is deleted (or its photo is replaced), delete the old photo file from `wwwroot/uploads/rooms` if it exists. |

## 13. Folder structure (at the end of the project)

```
HostelManager
|-- Controllers
|     AccountController.cs, DashboardController.cs, OwnerProfileController.cs,
|     HostelController.cs, RoomController.cs, BedController.cs,
|     ResidentController.cs, PaymentController.cs, ReminderController.cs
|-- Models
|     OwnerProfile.cs, Hostel.cs, Room.cs, Bed.cs, Resident.cs, Payment.cs,
|     PaymentStatus.cs, ReminderLog.cs, ViewModels (small classes for pages)
|-- Data
|     HostelDbContext.cs, DbSeeder.cs   (DbSeeder creates only the roles Owner and Resident)
|-- Services
|     BillingRules.cs, EmailSender.cs, ReminderService.cs (background service)
|-- Views
|     Account, Dashboard, OwnerProfile, Hostel, Room, Bed, Resident, Payment, Shared
|-- PrivateUploads/payments        (screenshots, not public)
|-- appsettings.json               (connection string, ReminderTime)
|-- Program.cs
|-- PROJECT_RULES.md
```

## 14. Phases and prompts

Paste **only one phase at a time.**

**Why login comes first now:** every hostel must belong to an owner (BR19). So owners must be able to register and log in **before** we create hostels.

| Phase | What we build |
|-------|---------------|
| 0 | Create the project |
| 1 | Login: owner Register, Login, Logout (Identity) |
| 2 | Owner profile and Hostels (unlimited, own only) |
| 3 | Rooms and Beds |
| 4 | Residents (owner side, creates the resident login) |
| 5 | Resident area (resident dashboard) |
| 6 | Payments |
| 7 | Dashboards and Pending list |
| 8 | Reminders |
| 9 | Final review |

### Phase 0: Create the project

```
PHASE 0. Read PROJECT_RULES.md. Do only Phase 0.
Create an ASP.NET Core Web App (Model-View-Controller) named HostelManager, authentication None, HTTPS on, using the latest LTS .NET installed. (Command: dotnet new mvc -n HostelManager --auth None). Install the two Phase 0 NuGet packages from Section 5 with the matching version. Add a .gitignore that includes PrivateUploads/. Run the site. Explain every default folder and file of the template (Program.cs, Controllers, Models, Views, wwwroot, appsettings.json) in simple words. Do not create any model yet.
```

**Test checklist:** the site opens with the default Welcome page. No red errors. You can say what Controllers, Models, Views and Program.cs are for.

### Phase 1: Login (Identity) and owner registration

```
PHASE 1. Read PROJECT_RULES.md. Do only Phase 1.
Add ASP.NET Core Identity by hand (no scaffolded Razor Pages). Install the Phase 1 package. Create HostelDbContext inheriting IdentityDbContext<IdentityUser>, add the connection string and AddDbContext/UseSqlServer, AddIdentity with roles, cookie login paths. Create the OwnerProfile model (Section 7) with a unique index on UserId. Create DbSeeder that creates ONLY the two roles Owner and Resident (no owner account is seeded, BR1). Run the migration InitialCreate with dotnet ef and update the database. Build AccountController with: Register (public, creates an Identity user with DisplayName, Email, UpiId, Password and ConfirmPassword, puts it in role Owner by server code, creates its OwnerProfile, then logs in), Login, Logout, ChangePassword, AccessDenied, and their views. Validate that UpiId contains exactly one '@'. Make the whole site require login except Login and Register. The Home page after login shows 'Welcome, <DisplayName>'. Never accept a role from a form field. Explain authentication vs authorization, cookies, roles, UserManager, SignInManager, migration, and async/await slowly, as I am a beginner.
```

**Test checklist:**

- Registering a new owner works and logs them in. The Home page greets them by name.
- In SQL Server Object Explorer, the new user appears in `AspNetUsers`, in `AspNetUserRoles` with role `Owner`, and has one row in `OwnerProfiles`.
- Logout then Login works. A wrong password shows a friendly message.
- Opening any page while logged out goes to Login.
- A second owner can register with a different email. The same email twice is refused.
- Registration cannot create a Resident role (there is no role field on the form).

### Phase 2: Owner profile and Hostels (unlimited, own only)

```
PHASE 2. Read PROJECT_RULES.md. Do only Phase 2.
Build the OwnerProfileController (Owner only): the owner can view and edit their own DisplayName and UpiId. Then add the Hostel model (Section 7, with OwnerId), DbSet<Hostel>, unique index on OwnerId + Name, foreign key to AspNetUsers with Restrict, and a migration. Build HostelController (Owner only) with Index, Create, Edit, Delete (GET + POST). OwnerId is set by the server from GetOwnerId() (rule 4.14), never from the form. Every query and every action that receives an id must follow BR20 and BR21 (filter by OwnerId, return NotFound() otherwise). The Hostel list must work for 0, 1 or many hostels (BR18), show a friendly 'You have no hostels yet' message when empty, and have a 'Create hostel' button. Explain Model, DbContext, DbSet, connection string, Dependency Injection, foreign key, and why we filter by OwnerId. Show the flow: Browser, Controller, DbContext, DbSet, Database.
```

**Test checklist:**

- A new owner sees "You have no hostels yet", then can create 1, 2, then 5 hostels (no limit).
- Edit and delete work (delete only when the hostel has no rooms or residents).
- Leaving Name empty shows a validation message. The same name twice for one owner is refused.
- Create two owners, Owner A and Owner B. Both can create a hostel named "Madhu".
- **Isolation test:** log in as Owner A, note the URL of A's hostel (for example `/Hostel/Edit/3`). Log in as Owner B and open that same URL. It must show Not Found (404).
- Owner A's Hostel list never shows Owner B's hostels.

### Phase 3: Rooms and Beds (including Change Request)

```
PHASE 3. Read PROJECT_RULES.md (including BR27 to BR31 and Section 12.8 to 12.10). Do only Phase 3.
Add Room (with optional ImageFileName) and Bed models, DbSets, relationships, unique indexes and DeleteBehavior.Restrict as in Section 7, then run a migration. Build RoomController: list rooms of one of MY hostels showing Total beds, Filled beds, and Available beds calculated with Count() (BR29, never stored), plus the room photo if present; create a room asking ONLY for Room number, optional Room photo, and Number of beds (BR28, auto-creates Bed 1 to Bed N), and after saving redirect to Room Details (BR31); build Room Details showing the photo, Total beds, Filled beds, Empty beds (all calculated with Count(), never stored), and a table of beds with Bed number, status (Filled or Empty), and resident name (do NOT add an 'Add resident' button yet—that comes in Phase 4); edit room number and optional photo; delete room (BR6, and remove photo file per 12.10). Build BedController: list beds of a room showing each bed as Filled (with resident name) or Available (BR29), add one bed (next number), delete a bed (refuse if filled per BR30, and follow BR6). Add links Hostel > Rooms > Details / Beds. Follow BR20, BR21 and BR22 on every action: the hostel, room or bed must belong to the logged-in owner (check through Hostel.OwnerId), else NotFound(). Explain foreign keys, navigation properties, Include(), ThenInclude() and one-to-many in simple words with a picture.
```

**Test checklist:**

- Room 101 with 1 bed (and an optional photo) and room 102 with 6 beds (no photo) can both be created; the Create form asks only for Room number, optional Room photo, and Number of beds.
- After saving a new room, the browser redirects to `/Room/Details/{id}`.
- Room Details shows the room photo (when present), Total beds, Filled beds, and Empty beds (all calculated with `Count()`), and a table of beds with Bed number, status (Filled or Empty), and resident name (with no 'Add resident' button).
- Room list shows Total beds, Filled beds, and Available beds calculated with `Count()` (and displays the photo thumbnail when present) plus a Details link.
- Room 102 shows Bed 1 to Bed 6, each marked Filled (with resident name) or Available/Empty.
- The same room number twice in one hostel is refused. The same room number in another hostel is allowed.
- A hostel with rooms cannot be deleted, a room with beds cannot be deleted, and a filled bed cannot be deleted (BR6, BR30)—all show friendly messages.
- **Isolation test:** Owner B cannot open (including `/Room/Details/{id}`), edit or delete Owner A's room or bed by typing its URL (404). Owner B cannot create a room by tampering the HostelId to Owner A's hostel.

### Phase 4: Residents (owner side)

```
PHASE 4. Read PROJECT_RULES.md. Do only Phase 4.
Add the Resident model (including HostelId, IsActive and UserId), unique indexes on Email, BedId and UserId, DbSet, migration. Build ResidentController for the Owner: list (only residents of MY hostels, with Hostel, Room, Bed, NextDueDate), create, edit, details, 'Mark as left' (BR4) and delete only if no payments (BR15). In Create: one dropdown of FREE beds of MY hostels shown as 'Hostel - Room - Bed'. The server sets Resident.HostelId from the chosen bed's hostel and re-checks that the bed belongs to me (BR22). NextDueDate is set automatically with BillingRules.AddPeriods(JoinDate, 1) (create the BillingRules class now, default option A). In Create also create the resident's Identity user (email + temporary password typed by the owner), put it in role Resident and save its Id in Resident.UserId. Show a friendly message if the email is already used (BR24). In Edit: the owner can change NextDueDate and move the resident to another free bed of MY hostels (update HostelId too). Add an owner-only 'Reset password' action. Update the Hostel list page to show number of rooms, number of beds and residents currently staying using Count() (BR5). Explain unique indexes, nullable foreign keys (int?), UserManager.CreateAsync and async/await again.
```

**Test checklist:**

- Join date 10 Jan gives NextDueDate 10 Feb automatically.
- A bed that has a resident no longer appears in the free-bed dropdown.
- "Mark as left" makes the bed free again and keeps the resident record and HostelId.
- The owner can edit NextDueDate by hand.
- The Hostel list shows correct counts for each hostel.
- Using an email that already exists shows a friendly message and creates nothing.
- **Isolation test:** Owner B's resident list never shows Owner A's residents. Owner B cannot open Owner A's resident by URL (404). Owner B's free-bed dropdown never shows Owner A's beds.

### Phase 5: Resident area

```
PHASE 5. Read PROJECT_RULES.md. Do only Phase 5.
Build the Resident 'My Dashboard' (role Resident only): shows the resident's own hostel name, room number, bed number, monthly fee and next due date. The resident is found from the logged-in user's Id matched to Resident.UserId (BR7), never from the URL. After login, an Owner goes to the Owner home and a Resident goes to My Dashboard. Residents can use ChangePassword. Make sure a Resident cannot open any Owner page (Access Denied) and an Owner cannot open resident pages. Explain the difference between [Authorize] and [Authorize(Roles = "...")].
```

**Test checklist:**

- A resident logs in with the temporary password and sees only their own room, bed and due date.
- A resident who types an owner URL (for example /Hostel) is blocked (Access Denied).
- A resident who has left (IsActive false) sees a clear message ("You are no longer staying in this hostel") and no payment options.
- Logout works and the Back button does not show private pages.

### Phase 6: Payments

```
PHASE 6. Read PROJECT_RULES.md. Do only Phase 6.
Add PaymentStatus enum and Payment model, DbSet, migration. Resident side (PaymentController, role Resident): Payment page with the three sections from Section 9 (the UPI ID comes from the OwnerProfile of the owner of the resident's hostel, BR16; months dropdown 1 to 12; total shown on screen; upload form), save the screenshot following Section 12, create the Payment as Pending, enforce BR10, BR11, BR12. 'My payments' history page. Owner side: list of Pending requests of MY hostels' residents only, details page with the screenshot, Approve and Reject (with optional reason). Approve must follow the exact 7 steps in Section 9, BR9 and BR21. Serve screenshots only through the protected Screenshot action (12.6, BR26). Explain IFormFile, enum, file upload, ThenInclude, and why the amount is calculated on the server.
```

**Test checklist:**

- The resident sends 1 month with a PNG. A Pending request appears for **their** owner only.
- The Payment page shows the UPI ID of that resident's own owner (test with two owners who have different UPI IDs).
- A second request while one is Pending is refused.
- A .pdf or a file over 5 MB is refused.
- The owner approves: Status = Approved and NextDueDate moves from 10 Feb to 10 Mar (from the OLD due date, even if approval is on the 15th).
- Pressing Approve twice does not move the date twice.
- A 3-month request moves the date three periods.
- Reject leaves NextDueDate unchanged.
- **Isolation test:** Owner B cannot see, approve or open the screenshot of a payment that belongs to Owner A's resident. Another resident cannot open this resident's screenshot link.

### Phase 7: Dashboards and Pending list

```
PHASE 7. Read PROJECT_RULES.md. Do only Phase 7.
Build the Owner Dashboard (own data only, BR20): for each of MY hostels show rooms, beds, residents staying and free beds (works for any number of hostels, BR18); the number of Pending payment requests; a table of residents who are due within 1 day or already overdue with columns Name, Hostel, Room no, Bed no, Due date, Days overdue, Amount. Add a hostel filter dropdown on the table (All my hostels, or one hostel). Add the status banner on the Resident dashboard (Due tomorrow, Due today, Overdue by N days, or All paid up). Use simple LINQ with Include, Where, OrderBy and a small ViewModel class. Explain each LINQ line.
```

**Test checklist:**

- Change a resident's due date by hand to tomorrow, today and last week. The owner table and the resident banner change correctly. A resident whose due date is far in the future appears nowhere in the list.
- A resident who has left does not appear in the due or overdue list.
- The hostel filter works and only lists the owner's own hostels.
- **Isolation test:** Owner B's dashboard counts and tables never include Owner A's data.

### Phase 8: Reminders (email and daily job)

```
PHASE 8. Read PROJECT_RULES.md. Do only Phase 8.
Add ReminderLog model (with OwnerId), migration, and MailKit. Create EmailSender (reads SMTP settings from User Secrets; if email is not configured, it writes the message to the console log instead, so I can test without a real mailbox). Create ReminderService as a BackgroundService following Section 11 exactly: hourly wake-up, ReminderTime setting, the daysLeft table, individual emails for residents, ONE summary email per owner per day listing only that owner's residents (BR25), no duplicates using ReminderLog. Use IServiceScopeFactory to get HostelDbContext inside the background service and explain why. Register everything in Program.cs. Add an owner-only page 'Run reminders now' that runs the check for the logged-in owner's hostels only, for testing. Explain User Secrets, BackgroundService, scope and SMTP. Show me how to set a Gmail App Password in User Secrets.
```

**Test checklist:**

- With a resident due tomorrow, "Run reminders now" sends (or logs) one resident email and one owner summary containing Name, Hostel, Room no, Bed no, due date.
- Pressing "Run reminders now" again does not send duplicates.
- A resident 5 days overdue gets a message dated today.
- After the owner approves a payment, the next run sends nothing for that resident.
- **Isolation test:** with two owners that each have a due resident, each owner's summary lists only their own resident.
- No password appears in any committed file.

### Phase 9: Final review

```
PHASE 9. Read PROJECT_RULES.md. Do only Phase 9. Do not add features.
Review the whole project against every rule in PROJECT_RULES.md (Sections 4, 6, 7, 8, 9, 10, 11, 12). Produce a table: rule number, PASS or FAIL, file and line. Fix every FAIL with the smallest change. Specifically check: every controller (except Account) has [Authorize]; every POST has [ValidateAntiForgeryToken]; no secrets in code; EVERY query on Hostel, Room, Bed, Resident, Payment and ReminderLog for an owner is filtered by the owner's Id (BR20, BR21, BR22); every action that receives an id loads it with the ownership check and returns NotFound() otherwise; Resident data is never found by an Id from the URL; the Register page cannot create any role except Owner; no code assumes a fixed number of hostels (BR18); all due-date math goes through BillingRules.AddPeriods; screenshots are outside wwwroot. List every controller action in a table with its ownership check. Then give me: the complete project flow, the important keywords used, what I learned, common interview questions from this project with simple answers, and a short way to describe this project in an interview.
```

## 15. Helper prompts

**Fix prompt (when an error appears)**

```
I got this error: [paste the full error text and say which step you were doing]. First explain the error in simple words (what it means and why it happened). Then show the smallest fix, explain what was wrong, why it was wrong, and what the corrected code does. Do not change anything unrelated. Do not start the next phase.
```

**Explain prompt (when you do not understand code)**

```
Explain this code like a tutor to a beginner: [paste code]. First show the code, then break it into small parts. Explain every keyword, symbol and variable, what happens when it runs, and why we write it. Use a real-world example.
```

**Rule check prompt (use after any phase if you feel something is off)**

```
Check the code of this phase against PROJECT_RULES.md. List every rule that is broken and fix only those.
```

**Isolation check prompt (use after every phase from Phase 2 onward)**

```
Security check for multi-owner data isolation (BR20 to BR22). List every controller action added or changed in this phase. For each one, show the exact line that limits the data to the logged-in owner, or say MISSING. Fix every MISSING with the smallest change.
```

## 16. Common mistakes the agent must avoid

| Mistake | Correct behaviour |
|---------|-------------------|
| Loading a record with only `FirstOrDefault(x => x.Id == id)` | Always include the owner check (BR21) |
| Taking `OwnerId` or `HostelId` from a form and trusting it | OwnerId comes from the login (`GetOwnerId()`); HostelId, RoomId and BedId are re-checked (BR22) |
| Letting the Register page set the role | Role `Owner` is assigned by server code (BR1) |
| Seeding an owner or hostels, or writing "two hostels" in code or text | No seeded owner or hostel, any number of hostels (BR18) |
| Making Hostel name unique for the whole system | Unique per owner (BR23) |
| Losing the owner of a resident who left | Keep `Resident.HostelId` (BR4) |
| Putting the UPI ID in appsettings | Each owner's UPI ID is in `OwnerProfile` (BR16) |
| Sending one reminder summary mixing all owners | One summary per owner (BR25) |
| Counting the new due date from today or the approval date | Always from the old due date (Section 10) |
| Writing due-date math in many places | Only `BillingRules.AddPeriods` |
| Taking the amount from the form | Calculate on the server (BR11) |
| Allowing Approve on an already Approved payment | Check `Status == Pending` first (BR9) |
| Saving "residents staying" in the Hostel table | Calculate with `Count()` (BR5) |
| Deleting a resident who left | Mark as left (BR4) |
| Saving screenshots under `wwwroot` | `PrivateUploads/payments` plus a protected action (Section 12) |
| Using the original upload file name | Use a GUID name (12.3) |
| Finding the resident with `?residentId=5` | Find the resident from the logged-in user (BR7) |
| Hiding a link and thinking it is secure | Add `[Authorize(Roles = ...)]` and the ownership filter (Section 8) |
| Putting the email password in `appsettings.json` | User Secrets (4.11) |
| Creating several features in one phase | One phase at a time |
| Mixed .NET package versions | Same major version everywhere (Section 5) |
| Sending the same reminder twice in a day | Check `ReminderLog` first (Section 11) |

## 17. Final acceptance checklist (the project is finished when all are true)

- Any person can register as an owner. Each owner can create any number of hostels (0, 1, 2 or many). No hostel is predefined.
- **Owner A can never see or change Owner B's data**, even by typing URLs or changing form values.
- Rooms can have different bed counts (1 bed, 6 beds).
- Every bed holds at most one active resident.
- Each owner can see, in one list, who is pending with Name, Hostel, Room no, Bed no, Due date and Amount, for their own hostels.
- A resident logs in and sees only their own information.
- A resident sees the UPI ID of their own owner and can send a payment request with a screenshot for 1 to 12 months.
- The owner approves or rejects. Approval moves the due date from the old due date. A late payment does not move the cycle.
- The owner can edit any due date by hand.
- Reminders go to the resident and to that resident's owner (one summary per owner) one day before the due date, and daily after it, until payment is approved. No duplicates.
- No secrets in Git. Screenshots are private.

## 18. Known limits of this version (to improve later)

| Limit | Meaning |
|-------|---------|
| No email confirmation on owner Register | Anyone can register with any email address, even one they do not own. Add email confirmation before real public launch |
| No password reset by email ("forgot password") | Owners cannot reset their own password. Residents get a new password from their owner |
| A resident cannot be in two hostels with the same email | The resident email must be unique in the whole system (BR24) |
| Background reminders need an always-on server | They stop when the website stops |
| No online payment | Payments are confirmed by the owner by hand, by design |
| No billing or subscription for owners | If you later sell this as a product, plans and payments for owners are a separate project |

## 19. Public Browse & Hostel Photo Rules

| # | Rule |
|---|------|
| BR34 | **Public browsing:** guests may open `Home/Hostels`. `Home/Details` needs login (any role). This extends the "Not logged in" row of Section 8. |
| BR35 | **Vacancy privacy:** Browse pages never show vacant beds, filled beds, occupancy, bed status, room numbers or resident information, except the owner-only box of the hostel's OWN owner on `Home/Details`. |
| BR36 | **Read-only public exception:** the Browse pages are the only exception to BR20 and BR21. Anyone may read a hostel's name, address, photos, each room's sharing text, price per bed and bathroom type, and the owner's display name. Never show residents, payments, beds, UPI details, email or phone. The owner's WhatsApp number shows only on `Home/Details`, only to a logged-in user. |
| BR37 | **Hostel photos:** up to 6 per hostel, `.jpg`/`.jpeg`/`.png`, max 5 MB, GUID names, folder `wwwroot/uploads/hostels`, only the file name stored in `HostelImages`. `HostelImages` uses `Cascade` (exception to "all Restrict"). Delete the files with the photo or hostel. |
| BR38 | **No fake ratings:** no reviews table yet, cards show `"New"`. |

**Section 7 addition (Hostel optional details):** `Hostel` also has optional `Description` (`string(1000)?`), `Amenities` (`string(500)?`, comma-separated), and `HouseRules` (`string(500)?`). `Room` also has `IsAirConditioned` (`bool`, shown as `"AC"` or `"Non-AC"` on `Home/Details`).

| T1 | **TESTING GUIDE AFTER EVERY FEATURE.** A feature is NOT finished until the agent prints a `TESTING GUIDE` containing: (a) **WHAT CHANGED** (every file created/changed + migration name); (b) **TEST SETUP** (required accounts, hostels/rooms, and setup steps); (c) **TEST CASES** table (`No \| Type \| Account \| Steps (URL & clicks) \| Expected result \| Pass/Fail`) covering all 10 types (Normal use, Validation, Authorization by role, Data isolation, Business rules, Security, Data checks with exact SQL query, Regression, Mobile/small-screen layout, Error & empty states); (d) **TIME-BASED RULES** (exact SQL `UPDATE` to backdate rows); (e) **HONESTY** (clearly separate what was actually run vs. manual tests left for the user); (f) **KNOWN LIMITS / LATER**. Print the full guide in chat at the end of the feature AND add a short summary under a `Testing` heading in `README.md`. |
| BR39 | **Complaints:** active residents only (`IsActive == true`), own hostel only, max 5 `Open` complaints at once, owner replies and updates status (`Open`, `InProgress`, `Resolved`, including reopening), never deleted by residents or owners, strict resident/owner isolation. |
| BR40 | **Feedback:** active residents only, own hostel only, rating `1–5` + comment (max 500), once every **15 days** counted from `CreatedAt` of the resident's most recent feedback **including** owner-hidden ones (`"You can give feedback again on <date>"`). Residents may edit (unless hidden by owner) or delete their own feedback. |
| BR41 | **Feedback soft delete:** owner **Remove** sets `IsHiddenByOwner = true` and `HiddenAt`; hidden rows remain in `Feedbacks` and are excluded from public display and the average rating. |
| BR42 | **BR35 & BR36 amended (Public Feedback):** `Home/Details` may display visible feedback stars, HTML-encoded comment, date, and `"Verified resident"`, never resident identity or contact details. |
| BR43 | **BR38 amended (Ratings):** `Home/Details` and `Home/Hostels` cards show real 1-decimal average rating and visible feedback count when visible feedback exists (or `"New"` when none exists). |

**Section 7 addition (Complaints & Feedback tables):** `Complaints` (`Id`, `ResidentId`, `HostelId`, `Title(100)`, `Message(1000)`, `Status`, `CreatedAt`, `OwnerReply(1000)?`, `RepliedAt?`, `UpdatedAt?`) and `Feedbacks` (`Id`, `ResidentId`, `HostelId`, `Rating`, `Comment(500)`, `CreatedAt`, `IsHiddenByOwner`, `HiddenAt?`); all relationships use `DeleteBehavior.Restrict`.

| BR44 | **Footer:** one shared partial `Views/Shared/_Footer.cshtml` is rendered by `_Layout.cshtml` on every page. It shows different quick links for a visitor, a Resident, and an Owner. It contains only links and fixed text, never database data. It links only to pages that exist. |
| BR45 | **Footer maintenance:** when a new main page is added (FAQ content, Terms, Contact, Admin pages, and so on), the footer must be reviewed in the same task. |
