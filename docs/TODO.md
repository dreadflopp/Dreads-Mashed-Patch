# Maintenance TODO

## Low priority

- [ ] Revisit repeated discovery, filtering and dispatch in [Program.cs](../DreadsMashedPatch/Program.cs) if maintaining the existing handlers becomes error-prone. The project treats Skyrim’s record types as fixed. There is no need to build a registration system for future types. Preserve [processing order and record-specific exceptions](DEVELOPMENT.md#record-discovery-and-dispatch) in any refactor.
