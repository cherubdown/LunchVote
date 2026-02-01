# LunchVote.net Technical Specification

## 1. Project Overview

**LunchVote.net** is a web application that enables groups of friends to collaboratively decide where to eat lunch by suggesting lunch places and voting on them for a specific day. The core unit of organization is the **FriendGroup** — a private group that users join via a shareable invite link. All voting, suggestions, and history are scoped to a FriendGroup.

The application tracks a global (or tenant-scoped) list of **LunchPlaces** that grows over time as users suggest new locations. Each **LunchEvent** (one per day per FriendGroup) records suggestions, votes, the winning place, and post-event ratings (1–5 stars).

The app emphasizes simplicity, security, and a seamless sharing experience.

## 2. High-Level Architecture

The solution will be a multi-project ASP.NET Core 9.0 solution:

- **LunchVote.Api**  
  ASP.NET Core Web API project (controllers for all backend logic, authentication, and data access).

- **LunchVote.Web**  
  ASP.NET Core MVC project (Razor views, controllers for server-rendered pages, authentication UI). The primary user experience will be server-rendered MVC pages for fast load times and SEO-friendly shareable links.

- **LunchVote.Shared**  
  .NET class library containing:
  - Shared DTOs
  - ViewModels
  - Entity POCO extensions
  - Constants/enums
  - Validation attributes
  - Any code that both Api and Web projects need to reference.

- **LunchVote.Infrastructure** (optional, can be folded into Api)  
  Entity Framework Core DbContext, migrations, and repository/pattern implementations.

All projects target **.NET 9.0**.

## 3. Technology Stack

- **Runtime**: .NET 9.0
- **Backend**: ASP.NET Core Web API + ASP.NET Core MVC
- **Database**: PostgreSQL (via Npgsql provider)
- **ORM**: Entity Framework Core 9.0 (Code-First migrations)
- **Authentication/Authorization**: ASP.NET Core Identity with IdentityServer or built-in cookie + JWT support
  - Email + password login
  - Password reset flow
  - Optional external providers (Google, Microsoft) – phase 2
- **Frontend**: ASP.NET Core MVC with Razor views, Bootstrap 5, minimal client-side JS (vanilla or HTMX for progressive enhancement)
- **Hosting**: Designed for deployment on Linux containers (Docker) or Azure App Service / AWS ECS
- **Logging**: Serilog with PostgreSQL sink or console/Seq
- **Testing**: xUnit + FluentAssertions for unit/integration tests, Playwright for E2E

## 4. Core Entities & Data Model

User (extends IdentityUser)
├── Id (string, PK)
├── DisplayName
├── CreatedAt

FriendGroup
├── Id (Guid, PK)
├── Name (string)
├── CreatorId (FK → User)
├── InviteToken (string, unique, indexed)   // used for /invite/{token}
├── CreatedAt
├── IsActive (bool)

FriendGroupMember (many-to-many join)
├── FriendGroupId (FK → FriendGroup)
├── UserId (FK → User)
├── JoinedAt
├── Role (enum: Owner, Admin, Member)      // Owner = creator, future-proof

LunchPlace
├── Id (Guid, PK)
├── Name (string)
├── Address (string, optional)
├── GooglePlaceId (string, optional)       // for future maps integration
├── AddedByUserId (FK → User)
├── AddedAt
├── TimesSuggested (int)
├── TimesWon (int)

LunchEvent
├── Id (Guid, PK)
├── FriendGroupId (FK → FriendGroup)
├── EventDate (DateOnly)                   // one event per group per day
├── Status (enum: Open, VotingClosed, Completed)
├── WinnerLunchPlaceId (Guid, nullable → LunchPlace)
├── ClosedAt (DateTime, nullable)

Suggestion
├── Id (Guid, PK)
├── LunchEventId (FK → LunchEvent)
├── LunchPlaceId (FK → LunchPlace)
├── SuggestedByUserId (FK → User)
├── SuggestedAt

Vote
├── Id (Guid, PK)
├── SuggestionId (FK → Suggestion)
├── UserId (FK → User)
├── VotedAt
└── Unique constraint: (LunchEventId, UserId) – one vote per user per event

Rating
├── Id (Guid, PK)
├── LunchEventId (FK → LunchEvent)
├── UserId (FK → User)
├── Stars (int, 1–5)
├── Comment (string, optional)
├── RatedAt
└── Unique constraint: (LunchEventId, UserId)


## 5. Key Features & User Flows

### 5.1 Authentication
- Register / Login / Logout (standard Identity UI, customized Razor pages)
- Email confirmation on registration
- "Remember me" cookie authentication
- All pages except landing, login, register, and invite links require authentication

### 5.2 Creating & Joining FriendGroups
- Authenticated user → "Create New Group" → enters name → group created with unique InviteToken
- Group dashboard shows invite URL: `https://lunchvote.net/invite/{token}`
- Anyone with the link:
  - If logged in → automatically added to group and redirected to group dashboard
  - If not logged in → redirected to login/register, then added after successful auth
- Creator is Owner; future versions can promote admins

### 5.3 Daily Lunch Voting (per FriendGroup)
- Each group has at most one **open** LunchEvent per day (auto-created on first access or at midnight UTC)
- On group dashboard:
  - Shows today's event (or "Start today's vote")
  - List of current suggestions with vote counts
  - Button: "Suggest a place"
    - Modal/form: search existing LunchPlace or add new (name + optional address)
    - On submit → new Suggestion record, LunchPlace created/updated if new
  - Button next to each suggestion: "Vote" (one vote per user)
  - Owner/Admin can manually close voting → system calculates winner (highest votes, random tiebreaker)
- After voting closed:
  - Winner displayed prominently
  - Owner/Admin can mark event as "Completed" to enable ratings

### 5.4 Ratings & History
- For completed LunchEvents:
  - Each member can leave a 1–5 star rating + optional comment
  - Average rating and comment list displayed
- Group history page:
  - Calendar or list of past LunchEvents
  - Shows date, winner, vote counts, average rating
  - Global "Popular Places" leaderboard: LunchPlaces sorted by TimesWon and average rating

### 5.5 LunchPlace Management
- Places are global (shared across all groups)
- When a user suggests a new place, it is added to the master list
- Future enhancement: place search with Google Places API autocomplete

## 6. API Endpoints (LunchVote.Api)

All API endpoints require authentication (Bearer token or cookie) unless noted.

| Method | Route                              | Description                              | Roles/Permissions                  |
|--------|------------------------------------|------------------------------------------|------------------------------------|
| POST   | /api/auth/login                    | Login, returns JWT + refresh token       | Public                             |
| POST   | /api/auth/register                 | Register                                 | Public                             |
| GET    | /api/groups                        | List user's groups                       | Authenticated                      |
| POST   | /api/groups                        | Create new group                         | Authenticated                      |
| GET    | /api/groups/{groupId}              | Get group details + members              | Member                             |
| GET    | /api/groups/{groupId}/event/today  | Get today's LunchEvent + suggestions     | Member                             |
| POST   | /api/groups/{groupId}/suggest      | Suggest a place (body: placeName, address?) | Member                           |
| POST   | /api/groups/{groupId}/vote/{suggestionId} | Cast vote                          | Member, event open                 |
| POST   | /api/groups/{groupId}/event/close  | Close voting (calculate winner)          | Owner/Admin                        |
| POST   | /api/groups/{groupId}/event/complete | Mark event completed                   | Owner/Admin                        |
| POST   | /api/groups/{groupId}/rate         | Submit rating (body: stars, comment)     | Member, event completed            |
| GET    | /api/places/popular                | Global popular places leaderboard        | Authenticated                      |

Additional endpoints for history, members, invite validation, etc.

## 7. MVC Pages (LunchVote.Web)

- `/` – Landing page (public, explains app, links to register/login)
- `/invite/{token}` – Public endpoint that handles join logic
- `/groups` – List of user's groups
- `/groups/{id}` – Main group dashboard (today's vote, suggestions, voting UI)
- `/groups/{id}/history` – Past events with ratings
- Account management pages (Identity defaults customized)

## 8. Security Considerations

- All invite tokens are cryptographically random GUIDs stored hashed
- Rate limiting on login/register
- CSRF protection (built-in antiforgery)
- HTTPS only in production
- Input validation + EF Core parameterized queries (no SQL injection risk)
- Authorization policies:
  - [Authorize] on all group actions
  - Custom policy for Owner/Admin on sensitive actions

## 9. Deployment & Operations

- Dockerfiles for Api and Web projects
- PostgreSQL container or managed RDS/Azure Postgres
- CI/CD via GitHub Actions → Docker Hub → target host
- Environment variables for connection strings, JWT secrets, etc.

## 10. Future Enhancements (Out of Scope for v1)

- Real-time voting updates (SignalR)
- Mobile app (MAUI or React Native consuming API)
- Google Places integration for maps/autocomplete
- Daily reminder emails/notifications
- Multiple votes or ranked-choice voting
- Group chat

This specification provides a complete, production-ready blueprint for LunchVote.net using .NET 9.0, PostgreSQL, MVC frontend, and API backend with a shared library.
