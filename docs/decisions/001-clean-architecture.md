# ADR-001: Clean Architecture

**Status:** Accepted  
**Date:** 2026-12-05

## Context

Before starting the implementation, I wanted to decide how to structure the solution properly. Since the system consists of two separate applications, Control Service and Drone Worker, I had to consider how to organize their business logic, infrastructure and dependencies.

I didn't want to introduce unnecessary complexity, but I also didn't want everything to end up tightly coupled in a few projects.

## Decision

I decided to use Clean Architecture for both Control Service and Drone Worker, separating each application into four projects:

- Domain
- Application
- Infrastructure
- API / Host

There is also a Shared.Contracts project containing the messages that both applications use to communicate.

The main reason I chose this approach is to keep the business logic independent of the technologies used to implement the system. For example, the logic responsible for selecting a drone or calculating its battery consumption should not depend directly on RabbitMQ or Entity Framework Core.

## Alternatives I considered

Initially, I considered keeping only three .NET projects and separating the layers using folders. This would have been easier to set up, but the architectural boundaries would have been harder to enforce.

I also considered using Clean Architecture only for Control Service and keeping Drone Worker as a single project. However, after considering the responsibilities of Drone Worker, such as assignment execution, battery management, local persistence and recovery, I decided that separating its layers also makes sense.

## Trade-offs

This approach introduces more projects, project references and some additional development overhead. However, I believe the benefits of having clear dependencies, independent business logic and easier testing justify the additional structure.

I also don't want to introduce design patterns or abstractions just because they are commonly associated with Clean Architecture. I want to introduce them when there is an actual problem that they solve.

The goal is to keep the system structured and maintainable without overengineering it.