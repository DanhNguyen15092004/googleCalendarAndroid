# SKILL: Getting Started

## CRITICAL RULE
Before ANY task, you MUST:
1. Read: .claude/skills/schedule-notes/project-context.md
2. Check: ls .claude/skills/schedule-notes/
3. If adding feature → Follow adding-feature.md
4. ALWAYS announce: "Reading [skill-name] skill..."

## Golden Rule
If a skill exists, you MUST use it. No exceptions.

## Project Overview
This is a **Schedule & Notes Management System** for students:
- Backend: .NET 9 + EF Core + SQL Server + SignalR
- Mobile: Flutter
- Features: Schedule management, advanced notes, group collaboration, Google Calendar sync, AI suggestions

## When to Use Which Skill

### 1. Adding New Feature
**Trigger**: User says "add feature", "implement", "create new"
**Action**: Read and follow `adding-feature.md`

### 2. Understanding Project
**Trigger**: User asks "how does X work", "where is Y", "explain Z"
**Action**: Read `project-context.md` first

### 3. Fixing Bugs
**Trigger**: User says "fix bug", "error", "not working"
**Action**: Read `project-context.md` → investigate → follow debugging workflow

## Workflow Summary
```
User Request
    ↓
Read project-context.md
    ↓
Choose appropriate skill
    ↓
Follow skill instructions
    ↓
Complete task
```

## Important Notes
- Always read project-context.md FIRST
- Use TodoWrite tool to track progress
- Ask ONE question at a time
- Wait for user confirmation before proceeding to next phase
- Follow TDD approach (RED → GREEN → REFACTOR)
