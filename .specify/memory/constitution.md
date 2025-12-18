<!--
Sync Impact Report - Constitution Update
────────────────────────────────────────────────────────────────────────────────
Version Change: 1.0.0 → 1.1.0
Type: MINOR (New principle added)

Modified Principles:
  - Documentation & Localization Standards (NEW) - Requires Traditional Chinese (zh-TW) for all specifications, plans, and user-facing documentation

Templates Requiring Updates:
  ✅ plan-template.md - Constitution Check section aligns with new principles
  ✅ spec-template.md - Requirements section supports new principle validation
  ✅ tasks-template.md - Task categorization reflects principle-driven phases
  ⚠ All templates - Must enforce Traditional Chinese (zh-TW) for generated content

Follow-up Actions:
  - All future specifications must be written in Traditional Chinese (zh-TW)
  - All future plans must be written in Traditional Chinese (zh-TW)
  - All user-facing documentation must be written in Traditional Chinese (zh-TW)
  - Code comments for public APIs should use Traditional Chinese (zh-TW)
  - Internal technical documentation and inline code comments may use English
────────────────────────────────────────────────────────────────────────────────
-->

# Mars-Shopee Constitution

## Core Principles

### I. Code Quality Standards

All code MUST adhere to the following quality requirements:

- **Maintainability**: Code MUST be self-documenting with clear naming conventions; complex logic requires explanatory comments
- **Modularity**: Functions/methods MUST have single responsibility; classes MUST follow SOLID principles
- **Code Review**: All changes MUST pass peer review before merge; reviewers MUST verify adherence to quality standards
- **Linting & Formatting**: Code MUST pass automated linting and formatting checks; no warnings tolerated in production code
- **Complexity Limits**: Cyclomatic complexity MUST NOT exceed 10 per function; deeply nested code (>3 levels) requires refactoring justification
- **Documentation**: Public APIs MUST include inline documentation; architectural decisions MUST be captured in ADRs

**Rationale**: High-quality code reduces technical debt, accelerates onboarding, minimizes bugs, and ensures long-term maintainability. These standards are non-negotiable to prevent code rot.

### II. Testing Standards

Comprehensive testing is mandatory at multiple levels:

- **Test-First Development**: Tests MUST be written before implementation (Red-Green-Refactor cycle)
- **Coverage Requirements**: Minimum 80% code coverage for critical paths; 100% coverage for business logic
- **Test Types Required**:
  - **Unit Tests**: All functions/methods with business logic MUST have unit tests
  - **Integration Tests**: All API endpoints and service interactions MUST have integration tests
  - **Contract Tests**: All external API contracts MUST have contract tests to prevent breaking changes
  - **End-to-End Tests**: Critical user journeys MUST have E2E tests
- **Test Isolation**: Tests MUST be independent and executable in any order
- **Performance Tests**: Performance-critical code paths MUST include benchmark tests
- **Test Data**: Test data MUST NOT contain production data; use fixtures and factories

**Rationale**: Testing is the primary quality gate. Without comprehensive tests, confidence in changes evaporates and velocity drops due to fear of breaking changes.

### III. User Experience Consistency

User experience MUST be consistent, accessible, and intuitive:

- **Design System**: All UI components MUST follow the established design system; custom components require design review
- **Accessibility (WCAG 2.1 AA)**: All interfaces MUST be keyboard navigable; all images MUST have alt text; color contrast MUST meet WCAG standards
- **Responsive Design**: All interfaces MUST work across mobile, tablet, and desktop viewports
- **Performance Perception**: Initial page load MUST show content within 1 second; interactions MUST provide feedback within 100ms
- **Error Handling**: User-facing errors MUST provide clear, actionable guidance; never expose technical stack traces
- **Consistency**: Navigation patterns, terminology, and interaction patterns MUST be consistent across the application
- **User Testing**: New user flows MUST undergo usability testing before release

**Rationale**: Consistent UX builds user trust and reduces cognitive load. Accessibility is both a legal requirement and ethical imperative. Poor UX directly impacts adoption and satisfaction.

### IV. Performance Requirements

Performance is a feature and MUST meet defined benchmarks:

- **API Response Times**: 
  - P50: <200ms
  - P95: <500ms
  - P99: <1000ms
- **Database Queries**: No N+1 queries; all queries MUST be indexed; query time MUST NOT exceed 100ms
- **Frontend Performance**:
  - First Contentful Paint: <1.5s
  - Time to Interactive: <3.5s
  - Lighthouse Performance Score: >90
- **Resource Limits**:
  - Memory usage per service: <512MB baseline
  - CPU usage per service: <50% average
- **Scalability**: System MUST handle 2x expected peak load without degradation
- **Monitoring**: All services MUST emit performance metrics; alerts MUST trigger on SLO violations
- **Load Testing**: Performance-critical features MUST undergo load testing before release

**Rationale**: Performance directly impacts user satisfaction and retention. Slow systems frustrate users and increase operational costs. Performance issues are exponentially harder to fix after launch.

### V. Documentation & Localization Standards

All project documentation MUST adhere to localization requirements:

- **Traditional Chinese (zh-TW) Requirement**: All specifications, plans, and user-facing documentation MUST be written in Traditional Chinese (zh-TW)
- **Specifications**: Feature specifications in `.specify/` and `/specs/` directories MUST use Traditional Chinese
- **Plans**: Implementation plans (plan.md) MUST use Traditional Chinese
- **User Documentation**: README files, user guides, API documentation, and help text MUST use Traditional Chinese
- **Public API Comments**: Public-facing API documentation and comments MUST use Traditional Chinese
- **Exceptions Allowed**:
  - Code identifiers (variable names, function names, class names) may use English for technical compatibility
  - Internal technical notes and inline implementation comments may use English when documenting complex algorithms or technical decisions
  - Third-party integration documentation may reference English terms where unavoidable
- **Consistency**: Terminology MUST be consistent across all documentation; maintain a glossary for technical terms
- **Translation Quality**: Machine translation alone is insufficient; all Traditional Chinese content MUST be reviewed for accuracy and natural language flow

**Rationale**: Consistent localization ensures accessibility for the target user base and development team. Traditional Chinese documentation reduces cognitive load for Chinese-speaking stakeholders, accelerates onboarding, and ensures requirements are clearly understood. This standard reflects the project's commitment to serving Chinese-speaking markets and teams effectively.

## Development Workflow

All development work MUST follow this workflow:

1. **Feature Specification** (`/speckit.specify`): Define user stories with acceptance criteria in Traditional Chinese (zh-TW)
2. **Implementation Planning** (`/speckit.plan`): Design technical approach in Traditional Chinese; identify tests required
3. **Constitution Validation**: Verify planned approach meets all five principles
4. **Test Creation**: Write failing tests per Testing Standards (Principle II)
5. **Implementation**: Code to pass tests while adhering to Code Quality Standards (Principle I)
6. **UX Review**: Validate against User Experience Consistency (Principle III)
7. **Performance Validation**: Verify Performance Requirements (Principle IV) via benchmarks
8. **Localization Check**: Verify all user-facing content uses Traditional Chinese (Principle V)
9. **Code Review**: Peer review against all principles
10. **Merge**: Only after all gates pass

## Quality Gates

The following gates are MANDATORY before merge:

- [ ] All linting checks pass
- [ ] Code coverage meets 80% minimum (100% for business logic)
- [ ] All tests pass (unit, integration, E2E)
- [ ] Performance benchmarks meet defined SLOs
- [ ] WCAG 2.1 AA accessibility checks pass
- [ ] Design system compliance verified
- [ ] Traditional Chinese (zh-TW) localization verified for all user-facing content
- [ ] Peer review approved with constitution checklist
- [ ] Documentation updated in Traditional Chinese (if public API or user-facing content changed)

## Governance

### Amendment Process

1. Propose amendment via pull request to this file
2. Include rationale and impact analysis
3. Update version number per semantic versioning rules (see below)
4. Require approval from 2+ technical leads
5. Update `LAST_AMENDED_DATE` to approval date
6. Propagate changes to dependent templates within 1 week

### Versioning Rules

- **MAJOR (X.0.0)**: Principle removed, redefined, or made more restrictive (breaking change)
- **MINOR (0.X.0)**: New principle added or existing principle expanded
- **PATCH (0.0.X)**: Clarifications, wording improvements, non-semantic fixes

### Compliance

- Constitution supersedes all other development practices
- All pull requests MUST include constitution compliance checklist
- Violations require written justification and technical lead approval
- Repeated violations trigger architecture review

### Related Documentation

- Implementation planning: `.specify/templates/plan-template.md`
- Task organization: `.specify/templates/tasks-template.md`
- Feature specification: `.specify/templates/spec-template.md`

**Version**: 1.1.0 | **Ratified**: 2025-12-18 | **Last Amended**: 2025-12-18
