# League knowledge

Coach uses `search_league_knowledge` to search the Markdown files in this directory. The in-process search ranks headings and section text and returns the source filename, heading and text of each match. The local workshop can use it without an index, a search service or a Foundry IQ deployment. [Search implementation](../src/Swankers.Coach/Knowledge/KnowledgeSearch.cs)

For a rules question, start with the [league constitution](league-constitution.md), [roster and lineup rules](roster-and-lineup-rules.md), or [trade and waiver rules](trades-and-waivers.md). The [glossary](glossary.md) explains league terminology. The [draft notes](draft-notes-anchorage-falling.md) and [weekly digest](weekly-digest.md) describe their dated snapshot. Use league tools for the roster, projections and injury status in a new turn.

To explore how a ranking becomes an eval score, run the retrieval exercise in the [football evaluation workshop](../tests/Swankers.Evals/README.md). The knowledge loader excludes this README.
