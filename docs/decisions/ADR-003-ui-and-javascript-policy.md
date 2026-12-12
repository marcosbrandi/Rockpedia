# ADR-003: MudBlazor, dashboard home page and JavaScript policy

- Status: Accepted
- Date: 2026-12-04
- Decision owner: Rockpedia product owner

## Context

Rockpedia's initial frontend is Blazor WebAssembly. The product owner has specified MudBlazor as the UI component library, a statistics dashboard as the home page, drill-down from aggregate statistics to underlying catalog data, and a strict preference to avoid JavaScript entirely.

## Decisions

1. Use **MudBlazor** as the standard component library for the Blazor UI.
2. Make the home page a **Rockpedia catalog statistics dashboard**, not a static marketing/landing page.
3. Dashboard statistics must support **drill-down** into the records represented by a selected statistic or breakdown.
4. Compute aggregates through purpose-built API/database queries. Do not download the entire catalog to the browser for aggregation.
5. **Do not use JavaScript** for Rockpedia application features. Prefer Blazor/.NET APIs and MudBlazor components.
6. Review transitive/internal JavaScript interop requirements of third-party components. MudBlazor is not a zero-JavaScript library: its upstream project describes JavaScript use as minimal but acknowledges necessary interop, and its standard installation includes a JavaScript asset. MudBlazor usage does not automatically exempt a component from the policy. Select and verify components individually; do not include or invoke the JavaScript asset merely by copying the default installation instructions.
7. A JavaScript exception may be considered only when no viable Blazor/.NET alternative exists. The limitation, alternatives, scope and impact must be documented, and the product owner must explicitly approve the exception before implementation.

## Additional owner requirement — live data

8. After a relevant catalog database transaction commits, connected dashboards must reflect the change without a manual page refresh or periodic polling delay. The update is expected to be near-real-time.

## Consequences

- UI behavior should remain in Blazor and .NET wherever possible.
- Component selection must consider JavaScript interop requirements, not only appearance and convenience.
- Dashboard metrics and filters will be defined after the catalog domain and data shape are finalized.
- Dashboard queries should be efficient, paginated where appropriate, and return only the aggregates or drill-down records required by the UI.
- The dashboard must preserve the selected metric/filter context when navigating to its underlying list or detail view.
- Connected dashboards receive near-real-time change notifications after relevant catalog transactions commit and refresh affected aggregates through the API.

## Not decided by this ADR

- Exact dashboard metrics, chart types, filters and layout.
- Which specific MudBlazor components can be used without JavaScript interop, and whether any selected component justifies an explicitly approved exception.
- The precise PostgreSQL change-capture/outbox and SignalR dispatch design, including whether external database writers must be observed.
- Any specific charting package. A package will be selected only after checking its Blazor/.NET support and JavaScript dependencies.
