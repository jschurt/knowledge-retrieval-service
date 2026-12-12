# KEEP THE API SELF-DESCRIPTION IN SYNC WITH THE SERVICE'S SCOPE

This is a standing instruction for the assistant (Kiro), not a one-off task.

## Rule
Whenever the service's scope, capabilities, or externally observable behavior change, STOP and
re-evaluate whether the API's self-description must be updated — and raise it with the user if so.

The canonical self-description lives in `Program.cs`, in the Swagger/OpenAPI metadata:
`options.SwaggerDoc("v1", new OpenApiInfo { ..., Description = "..." })`.

## When this applies (triggers to watch for)
Proactively flag the description whenever we do things like:
- Add a new retrieval mode (e.g., lexical/keyword/BM25 search alongside the current SEMANTIC search —
  the description currently says "semantic search" and would become a lie).
- Add or remove supported document types (today: PDF, TXT, MD, HTML).
- Change the fundamental nature of the service (e.g., if it ever stopped being retrieval-only and
  started generating answers with an LLM — today it explicitly says "No LLM/generation").
- Add/remove endpoints or capabilities that change what the service is "for".
- Change auth model, limits, or anything a consumer reading the API docs would need to know.

## How to act
- Do NOT silently change the description. Point out that the scope changed, propose the updated
  wording, and let the user decide (consistent with the mentoring working mode).
- If a change clearly does NOT affect what the service does externally (pure refactor, internal
  perf), say so briefly and move on — no description change needed.

## Why
The API's description is a contract-level statement of what the service does. If it drifts from
reality, consumers (the React app, the MCP tool, future devs) are misled. Keeping it honest is cheap
if done at the moment of change, and painful to catch later.
