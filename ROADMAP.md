# Roadmap

Plan of record for building cryptostuff.

**Status: Phases 1–8 complete; Phases 9–12 begun.** All forty milestones
of Phases 1–8 have shipped — the fifteen of Phases 1–4, the eighteen of
Phases 5–7, which added persistence-backed create, update, and delete
operations, and the seven of Phase 8, which added CoinMarketCap as a second
market data provider — and every project they planned exists and is built
out. Their sections are kept as the historical plan of record — see git
history (`git log --oneline`) for the commit that closed each milestone.
Phases 9–12, fourteen milestones that add a web UI over the REST API, have
begun: Milestones 9.0, the design sign-off, 9.1, the web host's skeleton,
9.2, the API client, and 9.3, the shared presentation, are done.
`CryptoStuff.Web` serves the page shell around an empty Today screen, with a
status line that says whether the API is ready; its client covers every route
the screens to come will call, and those screens share one way to write
figures, times, failures, and tables.

Between Phases 7 and 8 a polish pass hardened what existed, as single changes
that are not milestones of this plan: an API key on every REST route but
health and OpenAPI (`Api:Key`, sent as `X-Api-Key`); a readiness probe at
`GET /health/ready`; counters for upstream requests, rate-limit retries, and
cache lookups on the `cryptostuff.upstream` meter; a container image for the
API, with a smoke check in CI; `UpstreamUnavailable` for a request that gets
no response at all; each coin's allocation in a portfolio valuation; and the
`lifo` and `hifo` cost-basis methods. The README describes each. The sections
for Phases 1–7 predate them and do not mention them; Phase 8's decisions and
milestones account for the ones a second provider touches.

After Phase 8, the CLI commands Milestone 8.7 ran against CoinMarketCap were
run against CoinGecko, the default provider, with a demo key, a check no
milestone had made. Everything Phase 8 touched behaved as its tests say,
including a coin that disappeared upstream after a watchlist, a portfolio and
an alert stored it. The run found five things, each fixed as a single change
that is not a milestone of this plan:

- `simple/token_price` keys its answer by each EVM address lower-cased, so a
  checksummed address failed as `NotFound`, a Phase 3 bug. An address
  starting `0x` now matches its key in any case.
- CoinGecko no longer sends developer data from `coins/{id}/history` or
  `coins/{id}`, so the `developer` command and route reported every figure as
  unavailable, which read as a coin with no repository activity. A history
  without developer data, or with every field of it empty, now fails as
  `Unsupported`, its detail naming CoinGecko, as CoinMarketCap's does.
- The demo plan refuses a market chart deeper than 365 days with a `401`
  (`error_code` `10012`), which read as a bare `UpstreamUnavailable`. The
  adapter always uses a demo key, so it now refuses such a chart before any
  call, with a detail naming the demo plan, as CoinMarketCap's adapter does
  for Basic.
- For ranges up to 90 days CoinGecko gave several points a day, and a chart
  point carries only its date, so a date appeared many times, a bug older
  than Phase 8. The chart is now asked for one point a day, at midnight UTC,
  and keeps the first point of each date, so it has the shape CoinMarketCap's
  has, and Milestone 8.6's contrast with CoinGecko's hourly points no longer
  holds.
- SQLite's provider stores a whole decimal as text ending in `.0`, so an
  amount read back from the database showed as `40000.0` in the CLI and the
  API, a bug older than Phase 8. Stored decimals are now read back without
  trailing zeros; the stored text and the schema are unchanged.

The deliverable is a cryptocurrency market data application: one core layer that
owns the domain workflow, an isolated CoinGecko API client beneath it, and two
presentation hosts above it — a console app and a minimal REST API. Phases 5–7
give the application state of its own — watchlists, a portfolio transaction
ledger, and price alerts — stored in a local SQLite database that both hosts
share. Phase 8 adds a second API client, for CoinMarketCap, beside the
CoinGecko one, and a setting that chooses between them at start-up. Phases
9–12 add a third presentation host, a web UI built with Razor Pages, which
opens no database and calls no market data provider: every screen is drawn
from the REST API's routes.

## Product scope

| Capability                       | CLI command                                   | HTTP route                          |
|----------------------------------|-----------------------------------------------|-------------------------------------|
| Live coin prices                 | `price <coins> <currencies>`                   | `GET /prices`                       |
| Token prices by contract address | `token <platform> <addresses> <currencies>`    | `GET /token-prices`                 |
| Historical market series         | `history <coin> <currency> <days>`             | `GET /historical-market-data`       |
| Coin detail                      | `coin <id>`                                    | `GET /coins/{coin}`                 |
| Developer repository activity    | `developer <id> <date>`                        | `GET /coins/{coin}/developer-data`  |

The API additionally serves `GET /health` and an OpenAPI document, with a Scalar
UI in Development only.

Phases 5–7 add the persisted capabilities below, with the same CLI/API parity.
CLI commands are noun-first (`watchlist <verb> …`); `<method>` is `average-cost`
or `fifo`, `<kind>` is `buy` or `sell`, and `<direction>` is `above` or
`below`.

| Capability             | CLI command                                                                                                      | HTTP route                                                                                     |
|------------------------|------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------|
| Manage watchlists      | `watchlist list`, `create <name>`, `show <id>`, `rename <id> <name>`, `delete <id>`                               | `GET`, `POST /watchlists`; `GET`, `PUT`, `DELETE /watchlists/{id}`                             |
| Watchlist coins        | `watchlist add <id> <coin>`, `remove <id> <coin>`                                                                 | `PUT`, `DELETE /watchlists/{id}/coins/{coin}`                                                  |
| Watchlist prices       | `watchlist prices <id> <currency>`                                                                               | `GET /watchlists/{id}/prices`                                                                  |
| Manage portfolios      | `portfolio list`, `create <name> <currency> <method>`, `show <id>`, `update <id> <name> <method>`, `delete <id>` | `GET`, `POST /portfolios`; `GET`, `PUT`, `DELETE /portfolios/{id}`                             |
| Portfolio transactions | `portfolio tx add <id> <kind> <coin> <qty> <price> <when> [--fee <fee>]`, `tx edit <id> <txid> …`, `tx delete <id> <txid>` | `POST /portfolios/{id}/transactions`; `PUT`, `DELETE /portfolios/{id}/transactions/{txId}` |
| Portfolio valuation    | `portfolio value <id>`                                                                                           | `GET /portfolios/{id}/valuation`                                                               |
| Manage price alerts    | `alert list`, `create <coin> <currency> <direction> <threshold>`, `show <id>`, `update <id> <direction> <threshold>`, `delete <id>`, `rearm <id>` | `GET`, `POST /alerts`; `GET`, `PUT`, `DELETE /alerts/{id}`; `POST /alerts/{id}/rearm` |
| Evaluate alerts once   | `alert check`                                                                                                    | `POST /alerts/check`                                                                           |

The API host also evaluates armed alerts periodically in the background; the
CLI, which exits after each command, evaluates only on `alert check`.

Upstream endpoints consumed: `simple/price`, `simple/token_price/{platform}`,
`coins/{id}/market_chart`, `coins/{id}`, and `coins/{id}/history`. Requests are
authenticated with a CoinGecko demo API key read from `CoinGecko:ApiKey` — user
secrets locally, the `CoinGecko__ApiKey` environment variable in deployment —
and sent as the `x-cg-demo-api-key` header.

Phase 8 serves the same capabilities, with no new command or route, from
CoinMarketCap when `MarketData:Provider` is `coinmarketcap`. Upstream endpoints
consumed then: `v3/cryptocurrency/quotes/latest`, `v2/cryptocurrency/info`, and
`v3/cryptocurrency/quotes/historical`, on the free Basic plan. Requests are
authenticated with a key read from `CoinMarketCap:ApiKey`, the same way, and
sent as the `X-CMC_PRO_API_KEY` header. CoinMarketCap has no developer data,
so `developer` and `GET /coins/{coin}/developer-data` answer `Unsupported`
under it.

Phases 9–12 add a web UI, with no new route or command. Each screen is drawn
from routes the API already serves:

| Screen     | What it shows and does                                                                                                                                            | API routes it calls                                                                                                       |
|------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------|
| Today      | Alerts triggered since your last visit, each portfolio's market value and unrealized profit and loss, the prices of a watchlist you pin, and a button that checks alerts now | `GET /alerts`, `GET /portfolios`, `GET /portfolios/{id}/valuation`, `GET /watchlists/{id}/prices`, `POST /alerts/check` |
| Market     | Prices for several coins in several currencies; token prices by platform and contract address                                                                     | `GET /prices`, `GET /token-prices`                                                                                        |
| Coin       | A coin's detail and market data per currency, its price chart with your trades and alert thresholds drawn on it, and its developer activity on a date              | `GET /coins/{coin}`, `GET /historical-market-data`, `GET /coins/{coin}/developer-data`, `GET /portfolios`, `GET /alerts`  |
| Watchlists | Create, rename, and delete watchlists; add and remove coins; prices in a chosen currency                                                                         | Every `/watchlists` route                                                                                                 |
| Portfolios | Create, update, and delete portfolios; record, edit, and remove transactions; the valuation at live prices                                                       | Every `/portfolios` route                                                                                                 |
| Alerts     | Create, update, re-arm, and delete alerts; see which are armed, triggered, or awaiting reset                                                                      | Every `/alerts` route                                                                                                     |

Every screen also shows whether the API is reachable and its database ready,
from `GET /health/ready`.

## Target structure

Thirteen projects once Phase 5 lands: six under `src/`, seven under `test/`.
Phases 1–4 built the first eleven; Milestone 5.3 adds `CryptoStuff.Persistence`
and `CryptoStuff.Persistence.IntegrationTests`, along with the local tool
manifest that pins `dotnet-ef`.

```
cryptostuff.slnx
global.json                       Directory.Build.props
Directory.Packages.props          .editorconfig
.github/workflows/ci.yml          .gitattributes
.config/dotnet-tools.json         (Phase 5) pins dotnet-ef

src/CryptoStuff.CoinGecko/        API client — sole owner of the wire format
src/CryptoStuff.CoinMarketCap/    (Phase 8) second API client — sole owner of its wire format
src/CryptoStuff.Core/             Queries, view records, results, mapping, caching, validation;
                                  (Phases 5–7) domain entities, repository interfaces, feature services
src/CryptoStuff.Persistence/      (Phase 5) EF Core + SQLite: DbContext, mappings, repositories, migrations
src/CryptoStuff.Composition/      Registration and HTTP pipeline wiring
src/CryptoStuff.Cli/              Console host
src/CryptoStuff.Api/              Minimal REST host
src/CryptoStuff.Web/              (Phase 9) Razor Pages web UI — calls the REST API, owns its wire types

test/CryptoStuff.CoinGecko.UnitTests/
test/CryptoStuff.CoinMarketCap.UnitTests/        (Phase 8)
test/CryptoStuff.Core.UnitTests/
test/CryptoStuff.Composition.UnitTests/
test/CryptoStuff.Cli.UnitTests/
test/CryptoStuff.Api.UnitTests/
test/CryptoStuff.Api.IntegrationTests/
test/CryptoStuff.Persistence.IntegrationTests/   (Phase 5)
test/CryptoStuff.Web.UnitTests/                  (Phase 9)
test/CryptoStuff.Web.IntegrationTests/           (Phase 9)
```

Both hosts reference `CryptoStuff.Composition`, which references
`CryptoStuff.Core`, which references `CryptoStuff.CoinGecko`. From Phase 5,
`CryptoStuff.Composition` also references `CryptoStuff.Persistence`, which
references `CryptoStuff.Core`. Dependencies point inward; no lower layer
references a layer above it, and `CryptoStuff.Core` never references EF Core.

Since then the CoinGecko reference has been inverted to match Persistence:
`CryptoStuff.CoinGecko` references `CryptoStuff.Core` and implements its
`ICryptocurrencyService`, `CryptoStuff.Composition` references it directly, and
`CryptoStuff.Core` references no other project. The README's Projects section
describes the structure as it stands.

Phase 8 adds the fourteenth and fifteenth projects, in Milestone 8.4:
`src/CryptoStuff.CoinMarketCap/`, the CoinMarketCap client and its
`ICryptocurrencyService` implementation, and
`test/CryptoStuff.CoinMarketCap.UnitTests/`. It sits where
`CryptoStuff.CoinGecko` does: it references `CryptoStuff.Core`, and
`CryptoStuff.Composition` references it. Neither client project references the
other.

Phase 9 adds the sixteenth to eighteenth projects, all in Milestone 9.1:
`src/CryptoStuff.Web/`, the web UI, with `test/CryptoStuff.Web.UnitTests/`
and `test/CryptoStuff.Web.IntegrationTests/`. `CryptoStuff.Web` references no
other project: it reaches the application only over HTTP, through the REST
API, and owns the types it reads the API's JSON into, as each client project
owns its provider's wire format. `CryptoStuff.Web.IntegrationTests` references
both `CryptoStuff.Web` and `CryptoStuff.Api`, to run them together.

## Definition of done

Every milestone is one `feature/`-prefixed branch, developed test-first, and
squash-merged into `master` only when all of the following hold:

- `dotnet build` completes with zero warnings.
- `dotnet format --verify-no-changes` reports no changes.
- `dotnet test` is green.
- The README reflects everything the milestone added.

Each milestone below states its README delta explicitly. Documentation is not a
phase of its own; it accrues continuously.

A milestone of Phases 9–12 that changes a screen is also done only when:

- The handoff summary's account of the tests added names, for each
  production change, the test seen failing before it was made.
- The screens it touches follow the design direction under
  [Decisions taken](#decisions-taken) and, where one exists, the screen's
  approved mockup in `docs/design/`; these bind every implementer and
  reviewer. The `frontend-design` skill, a plugin in the maintainer's
  environment rather than part of this repo, is how the design is applied
  where it is available; without it, they stay the reference.
- Every action it adds works with JavaScript turned off, which its markup
  tests assert.
- The Playwright layout check passes in CI with its pages added: no page
  scrolls sideways at 375, 768, or 1280 px wide, and no control is smaller
  than 44 × 44 px at 375 px.
- Keyboard focus is visible, `prefers-reduced-motion` is honoured, nothing is
  told by colour alone, and text contrast is at least 4.5:1.
- Screenshots of each screen it touches, at phone, tablet, and desktop widths,
  were compared against the screen's approved mockup in `docs/design/` at
  the widths the mockup covers, and against the written design direction
  otherwise: at tablet width, and for a screen with no mockup.

## Decisions taken

- **Project naming** uses the `CryptoStuff.*` prefix throughout.
- **Composition lives in its own project**, not in the core layer. Registration
  and the HTTP resilience pipeline are infrastructure concerns; keeping them out
  of `CryptoStuff.Core` leaves that layer free of dependency-injection and
  resilience package references, and avoids duplicating registration across two
  hosts.
- **The caching decorator depends on `ICryptocurrencyService`**, not on the
  concrete service. The undecorated implementation is registered under a service
  key and the decorator resolves it by that key, so further decoration stays
  possible.
- **FluentAssertions is pinned to v7**, whose licence terms carry no commercial
  restriction.
- **Test framework is xUnit v3 on Microsoft.Testing.Platform**, not classic
  VSTest — chosen in Milestone 1.2, matching the `OutputType=Exe`
  test-project scoping Milestone 1.1 already added in anticipation of it.

Taken for Phases 5–7:

- **EF Core with SQLite, confined to `CryptoStuff.Persistence`.** Core owns the
  domain entities and the repository interfaces and stays free of EF; the
  persistence project implements them, and Composition wires them in. Mapping
  is never done with data annotations on Core types, per the
  `persistence-efcore` rules overlay imported in Milestone `5.0`. Of the two
  places the overlay allows, the project uses only `IEntityTypeConfiguration<T>`
  types — one per entity, applied from the assembly — and keeps
  `OnModelCreating` empty of entity mapping, so each feature's mapping sits
  beside its repository.
- **One database file, shared by both hosts.** The default is
  `cryptostuff/cryptostuff.db` under the per-user local application-data folder,
  so the CLI and the API see the same data wherever they are launched from.
  `ConnectionStrings:CryptoStuff` overrides it.
- **Migrations are checked in and applied automatically** when either host
  starts (the CLI only before a command that uses the database). A design-time `DbContext` factory in the persistence project means
  `dotnet ef` never needs a CoinGecko key, and `dotnet-ef` is pinned as a local
  tool. The scaffolded `Migrations/` folder is marked `generated_code` in
  `.editorconfig`, so the style analyzers and `dotnet format` skip tool output.
- **Provider behaviour is tested against real SQLite database files.**
  Translation, migrations, unique constraints, and concurrency tokens are
  asserted only in `.IntegrationTests` projects, each test against its own
  temporary database file — the same engine and the same file-backed storage
  the application ships with, so the overlay's Testcontainers/Npgsql example
  doesn't apply. Files live in a `cryptostuff-tests` folder under the OS temp
  directory, named by GUID so parallel tests never share one, opened with
  `Pooling=False` and deleted on dispose; tests always set the connection
  string explicitly, so they never touch the user's real database. The overlay
  also permits the EF in-memory provider for mapping smoke tests; the project
  chooses not to use it, because the integration tests already check the
  mapping against the real engine. Core unit tests use hand-written fake
  repositories.
- **Persistence services are scoped.** The `DbContext`, repositories, and feature
  services live per scope; `ICryptocurrencyService` stays a singleton. The CLI
  uses one scope per invocation, and the alert background service one per tick.
- **Integer ids and case-insensitive unique names.** SQLite autoincrement keys
  keep CLI commands short and are never reused after a delete; watchlist and
  portfolio names are unique under `NOCASE` collation.
- **Decimals are stored as TEXT and computed in memory.** SQLite has no decimal
  type; TEXT keeps values exact, and no query orders or aggregates on a decimal
  or timestamp column server-side.
- **Write failures get their own error codes.** `Conflict` (`409`) for a
  duplicate name or a lost concurrency race, `RuleViolated` (`422`) for a broken
  domain rule such as an oversell or an unknown coin, and `PreconditionFailed`
  (`412`) for a stale `If-Match`. A failure may carry a detail message, which
  the API puts in ProblemDetails `detail` and the CLI prints. A non-generic
  `ServiceResult` covers operations with no value to return.
- **Coins are validated against CoinGecko on write**, so a stored id can never
  break a later price lookup. The CoinGecko API key therefore stays mandatory for
  every command.
- **Optimistic concurrency.** Portfolios and alerts carry a version token; a
  lost race is a `Conflict`. The portfolio API also exposes it as an `ETag` and
  honours an optional `If-Match`. The CLI, driven by one user, does not use
  ETags.
- **Updates replace the whole resource**, so CLI arguments stay positional; the
  one new option is `--fee`, beside `--json`.
- **Enumerations travel as lowercase text tokens** (`average-cost`, `fifo`,
  `buy`, `sell`, `above`, `below`, `armed`, `triggered`), parsed in Core so both
  hosts accept identical input and print identical output.
- **The ledger records Buy and Sell only**, each with an optional fee. Transfers
  are out of scope.
- **Cost basis uses the Strategy pattern**: average cost and FIFO, selectable
  per portfolio. Two algorithms chosen at runtime would otherwise be a switch
  repeated through the valuation code.
- **One alert evaluator, two triggers.** Core owns the evaluation; the API host
  runs it periodically in a background service, and the CLI's `alert check` and
  `POST /alerts/check` run it once. A triggered alert is recorded in its state
  and logged — no outbound notifications.
- **Background evaluation uses a plain `BackgroundService`, not a job
  library.** Alert evaluation is one job on a fixed interval in one process,
  and a missed or doubled tick is harmless: the next tick catches up, and the
  version token turns a race into a skipped alert. A `PeriodicTimer` driven by
  `TimeProvider` covers that with no new dependency and stays testable through
  a fake clock. Hangfire was considered and rejected: its SQLite storage is
  community-maintained, creates and migrates its own tables outside the
  checked-in EF migrations, and would contend with both hosts for the shared
  database file, while its durable queues, retries, and dashboard would go
  unused. Quartz.NET and Coravel were rejected as schedulers for a single
  fixed interval. Revisit if alerts gain outbound notifications that need
  durable retries, if the API runs as more than one instance, or if several
  scheduled jobs appear.

Taken for Phase 8:

- **CoinMarketCap, on its free Basic plan, is the second provider.** Basic
  allows commercial use, serves a year of daily history carrying price, market
  cap, and volume in any currency, and accepts slugs that mostly match
  CoinGecko's ids. CoinPaprika was the runner-up and was rejected: its free
  tier is licensed for personal use only, has no multi-coin price call, serves
  history in `usd` or `btc` only, and puts its CoinGecko id mapping behind a
  paid plan. CoinDesk Data (formerly CryptoCompare) reportedly retired its free
  tier in May 2026, CoinCap's free tier is about 500 credits a month, and
  DefiLlama covers token prices only. Revisit if Basic's terms change.
- **One provider per process, chosen at start-up.** `MarketData:Provider` is
  `coingecko`, the default, or `coinmarketcap`; any other value fails fast.
  Only the selected provider's API key is required. There is no automatic
  failover: the providers differ in currency coverage, series granularity, and
  developer data, so mixing them within one run would make output depend on
  which one answered.
- **CoinGecko ids stay the application's ids.** Stored watchlists, portfolios,
  and alerts stay valid under either provider. The CoinMarketCap adapter sends
  an id as a CoinMarketCap slug — the same text for most coins — through a
  checked-in override table where the two differ (`binancecoin` is `bnb`,
  `ripple` is `xrp`), and maps each result back to the id asked for. Platform
  ids in token queries are translated the same way. A coin with no
  CoinMarketCap match is `NotFound`, as an unknown coin is today, and adding
  an override is a one-line change. Neither Core nor the hosts ever see a
  CoinMarketCap slug.
- **A capability the provider lacks is a result, not an exception.** A new
  `Unsupported` error code (`501`) answers developer data under CoinMarketCap.
  That honours the Liskov rule against throwing `NotSupportedException` with
  one small contract addition. Splitting developer data into its own interface
  was rejected: it would refactor Core, both hosts, and the caching decorator
  for one operation.
- **Host text names no provider.** Messages and log text that say "CoinGecko"
  say "the market data provider" instead, so they stay true under either. So
  does README and comment text that says CoinGecko where it means whichever
  provider is called, such as what the readiness probe leaves alone and what
  the upstream counters count. Text about CoinGecko itself — its API key, its
  ids, its endpoints — keeps the name.
- **A request that gets no response is a result under either provider.** The
  CoinGecko client turns a refused connection, a DNS or TLS failure, or a
  dropped connection into a failed response with no status code, and its
  service maps that to `UpstreamUnavailable`. The CoinMarketCap client and
  service do the same; left as an exception it would surface as a `500`.
- **Metrics name the provider that was called.** The `provider` tag on
  `cryptostuff.upstream.requests` and `cryptostuff.upstream.retries` is
  `coingecko` or `coinmarketcap`, the tokens `MarketData:Provider` takes. Each
  client records its own request counter, with its own fixed set of `endpoint`
  templates and the `outcome` values `CoinGeckoClient` already uses, and
  `RateLimitRetryHandler` is told the provider's name instead of reading
  CoinGecko's. `cryptostuff.cache.lookups` gains no tag: a process has one
  provider.
- **Shared settings leave the CoinGecko section.** `CoinGecko:CacheSeconds`
  becomes `MarketData:CacheSeconds`, because the cache wraps whichever
  provider is selected. The rename is deliberate and keeps no fallback for the
  old key; the README calls it out.
- **Calls are shaped to Basic's limits, not metered against them.** Basic
  converts to one currency per call, so a price lookup makes one call per
  currency, and history is requested at daily granularity. The README states
  each command's credit cost; the client keeps no credit accounting of its
  own. The shipped `Alerts:EvaluationSeconds` of 60 does not fit: with one
  alert currency it spends the month's 15,000 credits in about ten days. The
  default stays, because CoinGecko is the default provider and the interval
  that fits depends on how many alert currencies exist, which start-up cannot
  know. Under CoinMarketCap the operator raises it, and the README says to
  what. A start-up warning and a longer default under CoinMarketCap were both
  rejected for that reason.
- **The container smoke check stays on the default provider.**
  `test/container-smoke.sh` gains no run under `coinmarketcap`. That only the
  selected provider's key is demanded is proved by Composition's unit tests,
  and a second container start would repeat them at the cost of CI time.
- **A price below zero is no price.** Nothing checks today that a live price
  is zero or more. A negative one would give a holding a negative market
  value, put the valuation's totals and unrealized profit and loss wrong with
  it, and take a coin's allocation outside 0 to 100 or, where the priced
  values nearly cancel, overflow the division and fail the valuation with
  `RuleViolated`. Alert evaluation reads live prices the same way. CoinGecko
  is not expected to send one, but a second provider is a second source to
  trust. Core therefore drops such an amount, so the coin comes back without
  one in that currency, as a coin the provider does not quote in it already
  does: a valuation leaves it out of the totals and lists it, an alert on it
  stays armed, and every other coin is still priced. The result does not say
  whether a quote was missing or dropped. Failing the whole lookup as
  `UpstreamUnavailable` was rejected: one bad quote would stop the valuation
  of a whole portfolio. The rule sits in Core, above every provider's
  adapter, and Milestone 8.3 delivers it.

Taken for Phases 9–12:

- **The web UI is a client of the REST API, not a third in-process host.**
  `CryptoStuff.Web` calls the API over HTTP with the API key, which it holds
  on the server, so the browser never sees `X-Api-Key`. It needs no market
  data provider key and opens no database: the API stays the one host behind
  every screen's reads and writes, and the only one evaluating alerts in the
  background. A third host over `CryptoStuff.Composition`, as the CLI is, was
  rejected: it would bypass the API the UI exists to front, repeat the
  request validation that lives in `CryptoStuff.Api`, need the provider's
  key, and add a third process writing to the shared SQLite file. The cost
  accepted is a second process to run and a second copy of the response
  shapes.
- **Razor Pages, with neither Blazor nor controllers.** Each screen is a page
  and its `PageModel`, whose handlers do for that one page what a
  controller's actions would. The maintainer excludes Blazor in every render
  mode, and with it `.razor` components rendered outside Blazor, which use
  its component model. MVC's controllers and views would add a layer that
  one page per screen does not need. A client-rendered single-page app —
  React, Vue, Svelte, or Angular — was rejected: it would replace Razor
  rather than build on it, bring npm, a bundler, and a JavaScript test stack
  beside `dotnet test`, and leave nothing working without JavaScript, while
  still needing a server to hold the API key. It earns that toolchain only
  for rich client-side interaction, which no planned screen has.
- **htmx enhances; every action works without it.** Each action is a plain
  link, or a plain form posting to a named page handler such as
  `OnPostRemoveTransactionAsync`. A handler answers a request carrying htmx's
  `HX-Request` header with a partial view, which htmx swaps into the page,
  and any other request with a redirect back to the page. Writes use `POST`,
  not `hx-put` or `hx-delete`, so the form and htmx reach the same handler.
  Razor Pages checks the antiforgery token on every `POST`: an htmx request
  made from a form sends the form's token field, and any other sends the
  token in a header the app names at start-up. htmx is one pinned file under
  `wwwroot/lib`, served by the app, with no CDN and no Htmx.Net package:
  telling an htmx request apart is a one-line check. jQuery and plain
  JavaScript of our own were rejected because each interaction would be
  hand-written script needing tests of its own; Alpine.js keeps client-side
  state, which the UI barely has; Hotwire Turbo and Unpoly do what htmx does,
  and htmx's per-element attributes map more directly onto page handlers.
- **No client-side build and no CSS framework.** The project starts from the
  empty `dotnet new web` template with `AddRazorPages()`, not from
  `dotnet new webapp`, which ships Bootstrap, jQuery, and jQuery Validation.
  The browser checks inputs from HTML attributes — `required`, `min`,
  `step="any"`, `inputmode="decimal"` — and the API's ProblemDetails field
  errors stay the final word. Razor's unobtrusive-validation attributes are
  switched off, since no script would read them.
- **The web project owns its wire types.** It reads the API's JSON into types
  of its own, as each client project owns its provider's wire format, rather
  than referencing `CryptoStuff.Core` for its view records. Drift between the
  two is caught by `CryptoStuff.Web.IntegrationTests`, which runs the real
  API in the same process, over a temporary SQLite file and with the market
  data provider's client substituted, as `CryptoStuff.Api.IntegrationTests`
  does, and points the web project's client at it. Both hosts declare a
  global `Program` class, so that project references one of them through an
  `extern alias`.
- **Charts are SVG drawn on the server.** A `<price-chart>` tag helper draws
  the price line from geometry — scales, ticks, the path — computed by plain
  C# and unit-tested on its own. There is no JavaScript chart library. Lines
  keep their width at any size (`vector-effect: non-scaling-stroke`), axis
  labels are HTML rather than SVG text so they never shrink with the chart,
  and a table of the same points follows it for screen readers.
- **Responsive is mandatory, and CI checks it.** Styles are written for a
  phone first and widen at 40 rem and 64 rem, and tables and the chart adapt
  to the width of their container, not the window. On a phone the navigation
  rail becomes a bottom bar, a wide table gives each row two ruled lines, or
  a third where its figures cannot fit in two, instead of scrolling
  sideways — keeping explicit `table`, `row`, and `cell` roles, so screen
  readers still read a table — form text is at least 16 px
  so iOS does not zoom, and every control is at least 44 px square. A
  Playwright check opens every page, served by the web host on a real local
  port against a faked API with deliberately long data, and fails if a page
  scrolls sideways at 375, 768, or 1280 px, or a control is smaller than
  44 × 44 px at 375 px; links inside running text are exempt, as WCAG
  allows. A second test lists every page route the app serves and fails if
  the check misses one. The check uses the core `Microsoft.Playwright`
  package with a fixture of its own, not a test-framework adapter. It lives
  in `CryptoStuff.Web.IntegrationTests` because `archetype/application.md`
  allows no other kind of test project, and a real browser is the real
  dependency that licenses one. CI installs Chromium alone, on both
  operating systems so that one `dotnet test` stays green on each, and
  caches it by Playwright version.
- **Refreshing spends the market data provider's quota.** The API never
  caches prices, token prices, or market charts, so every refresh that shows
  one calls the provider, within the same per-minute and monthly limits as
  the CLI and the API's background alert evaluation. Today refreshes on its
  own only every `Web:RefreshSeconds` seconds — 300 by default, `0` to turn
  it off — and only while its tab is visible, and the screens that show
  live prices refresh them on request. The README states the upstream calls
  each screen makes.
- **Times are shown in UTC**, labelled as such. A page rendered on the server
  does not know the browser's time zone, and learning it would take script
  on every page.
- **The web UI has no sign-in of its own and is reachable from the local
  machine only.** It holds the API key, so whoever reaches it reaches all the
  data. Its launch profile listens on `localhost`, and the compose file
  publishes its port on the host's loopback address only. The README says
  not to expose it; signing in, should it ever need exposing, is a milestone
  of its own.
- **No .NET Aspire.** Two launch profiles run the API and the web UI side by
  side, and Milestone 12.2's compose file runs them in containers; an
  AppHost project would add packages for that one convenience.
- **The API does not change in these phases.** Screens that would need a new
  route are left for later, each a milestone of its own: a coin search; the
  lots behind a valuation, or a portfolio valued under another cost-basis
  method beside its own; every time an alert triggered, not only the last;
  triggered alerts pushed to the browser instead of polled for; and a
  24-hour price change.

The design direction, "ledger and pencil", as Milestone 9.0's sign-off
approved it. The approved mockups of Today, Coin, and Portfolios are in
[`docs/design/`](docs/design/): static HTML that renders offline — open
`today.html`, `coin.html`, or `portfolios.html` in a browser — with a
screenshot of each at 375 and 1280 px in `docs/design/screenshots/`. Their
stylesheet, `docs/design/ledger.css`, holds the values below as custom
properties and rules, and nothing those three pages do not use, so it
settles what this text and a screenshot leave open. Start there before
building or reviewing a screen.

| Name          | Hex       | Role                                                                                      |
|---------------|-----------|-------------------------------------------------------------------------------------------|
| Ledger paper  | `#E8EEE6` | The background, a cool sage grey                                                          |
| Ruling        | `#B7C7B3` | The lines between ledger rows, and nowhere else                                           |
| Iron-gall ink | `#1E2B45` | Text, and gains: "in the black"; the market's price line, a total's rules, the focus ring |
| Red ink       | `#A8261B` | Losses, oversells, and actions that delete                                                |
| Pencil        | `#505C52` | Secondary text, axis ticks, the edges of inputs, and the marks you made                   |
| Highlighter   | `#F3D54E` | A stroke behind what is new since your last visit; never text, never the only sign        |

Every pair that carries text measures at least 4.5:1:

| Text          | On ledger paper | On highlighter |
|---------------|-----------------|----------------|
| Iron-gall ink | 11.98:1         | 9.71:1         |
| Red ink       | 6.02:1          | 4.88:1         |
| Pencil        | 5.95:1          | 4.82:1         |

Ledger paper on iron-gall ink, a primary button's text, is 11.98:1. Ruling
is 1.50:1 against the paper and the highlighter 1.23:1, too faint to carry
meaning alone: ruling only separates rows, an input's edge is pencil, and
whatever is highlighted also starts with the word "New". The pencil first
proposed, `#5A665C`, measured 4.14:1 on the highlighter and was darkened.

- **Two hands.** Recursive, one variable font served by the app: its Linear
  style (`"MONO" 0, "CASL" 0, "CRSV" 0.5`) for everything the market data
  provider and the ledger say, and its Casual style
  (`"CASL" 1, "CRSV" 1, "slnt" -5`) only for marks you made: your trades and
  thresholds on a chart, and the list of them under it. Text is 16 px,
  secondary text 14 px, and captions and the bottom bar 13 px; headings are
  18, 22, and 28 px, the larger two 24 and 36 px from 64 rem. Weights are
  400 for text; 500 for navigation links, column headings, and the list of
  a chart's marks; 600 for buttons, field labels, a mark's label or key on
  the plot, and a row's leading cell, except a coin in the pinned
  watchlist's prices, which stays 400; 700 for headings, the label of a
  total's row, whose figures stay 400, the numbers and letters of that
  list, and the words a problem's panel opens with; and 800 for a page's
  title, the wordmark, and the current screen in the navigation. Figures
  are tabular wherever they stack; there is no monospace and no all-caps
  label. A currency code is written lower-case, as the API gives it, after
  its figure, or once in the column heading where a whole table is in one
  currency.
- **Accounting conventions over colour.** A loss is red and in parentheses,
  `(1,005.69)`, so its sign never rests on colour alone; in a column, a
  figure that is not a loss leaves the width of a closing parenthesis after
  it, so the digits line up. A final total sits under a single rule and
  over a double one. A missing figure is said in words: `unpriced`,
  `no price`, `not reported`. An amount has two decimals or, below one, four
  significant digits with no zero past the second decimal, so the mockups'
  `0.00001300` is written `0.000013`. A time is written
  `3 Dec 2026, 07:10 UTC`, with no leading zero in the day, which the mockups
  write both ways.
- **Shape carries meaning.** Content is left-aligned; ledger tables have
  square corners, and only what can be pressed is rounded, by 8 px. One
  ledger line is 44 px, which is also the smallest a control may be. Focus
  is a 3 px ink outline, 2 px clear of the control.
- **Layout.** On a phone, a top line holds the wordmark and the status
  line, and a 56 px bottom bar the five screens: Today, Market, Watchlists,
  Portfolios, Alerts. From 40 rem the bar becomes a rail 10.5 rem wide, and
  13 rem from 64 rem, with the status line at its foot. The Coin screen has
  no entry of its own: while it shows, Market is marked as the current
  section. Content is at most 68 rem wide, and running text 38 rem. A
  table is laid out as a full table once its container is 34 rem wide, or
  54 rem for the seven-column ledger and valuation; narrower, each row
  takes two ruled lines, and a third wherever its figures cannot fit in
  two, as in the valuation and in a coin's market data. Today's alerts
  keep their two lines, a sentence over its price and time, at any width.
- **One bold element.** The Coin screen's chart, with your trades and alert
  thresholds pencilled onto the market's price line, is where the design
  spends its boldness; every other screen stays quiet. The line is ink,
  2 px. A buy is a filled pencil dot, a sell an open ring, a threshold a
  dashed pencil line, and a stroke across a triggered alert's line marks
  when it triggered. The plot is 15 rem tall; once the chart's container is
  40 rem wide it is 24 rem tall, with the denser ticks and each mark's
  label beside it. Narrower, the dots carry numbers and the thresholds
  letters, keyed to the list under the chart.
- **Motion answers you.** The one exception is the highlighter stroke on
  Today, drawn once on arrival, over about half a second, and not at all
  when reduced motion is asked for.
- **Errors say what to do next.** Each error code has a sentence naming what
  happened and the next step, such as, for a stale `If-Match`, "This
  portfolio changed since you opened it. Reload it, then make your change
  again." A problem's panel carries a red bar and opens with words that
  say what it is, and a field's error sits under the field.

---

## Phase 1 — Foundations

### Milestone 1.1 — `feature/repo-foundations`

`global.json` pinning the SDK, `Directory.Packages.props` for central package
management, and `.gitattributes`. Amend `Directory.Build.props` to add
`ManagePackageVersionsCentrally`, and scope the test-project properties
(`OutputType`, `IsPackable`, `NoWarn`) with a condition matching `Tests` rather
than `UnitTests`, so the integration-test project is not silently excluded.

The CI workflow is deliberately deferred to Milestone 1.2: it builds the
solution file, which does not exist until then, and adding it here would put a
red build on `master` for the duration of one milestone.

**README:** title and description, prerequisites (pinned SDK version, CoinGecko
demo key), and the build, test, and format commands.

### Milestone 1.2 — `feature/solution-skeleton`

Ten of the eleven projects and `cryptostuff.slnx`, each test project carrying
one trivial passing test to prove the harness runs. Add the CI workflow:
build, test, and format check, on `ubuntu-latest` and `windows-latest`, in
Release.

`CryptoStuff.Api.IntegrationTests` is deliberately deferred to Milestone 4.3:
`archetype/application.md` only licenses an `.IntegrationTests` project once
it exercises a real dependency, and this one has nothing to exercise until
the API host exists.

**README:** the project table and the dependency map, plus a CI badge and a note
on what CI runs. Also update `CLAUDE.md`, whose "No code yet" note goes stale
the moment this lands.

## Phase 2 — API client

### Milestone 2.1 — `feature/client-contracts`

The client interface, the response contract carrying success plus HTTP status
code plus a timeout flag, the base-address and API-key configuration helper, and
the URL-encoding helpers. Build the fake `HttpMessageHandler` test harness here;
every later milestone reuses it. No test performs real network I/O, ever.

**README:** the configuration section — where the API key comes from locally and
in deployment, and how it reaches CoinGecko.

### Milestone 2.2 — `feature/simple-price-endpoints`

Simple price and simple token price. Both parse the same nested
coin-to-currency-to-value price matrix. Tests cover comma-joined and
percent-encoded identifiers, the happy path, HTTP failure with the status code
captured, malformed JSON, an empty body, and a timeout distinguished from
caller-initiated cancellation.

**README:** the client project's row, listing the upstream endpoints covered so
far.

### Milestone 2.3 — `feature/market-chart-endpoint`

The market chart endpoint, including the custom JSON converter for CoinGecko's
two-element `[unixMilliseconds, value]` rows. Tests cover a round trip, the
wrong element count, a non-numeric element, and all three returned series.

**README:** extend the endpoint coverage list.

### Milestone 2.4 — `feature/coin-detail-endpoints`

Coin data and coin history. Both wire formats are large and deeply optional, so
tests must cover absent market data, absent developer data, and an absent nested
code-churn object.

**README:** endpoint coverage list complete; note the `dd-MM-yyyy` date format
the history endpoint requires.

## Phase 3 — Core

### Milestone 3.1 — `feature/service-result`

The result type, the error-code enumeration, and the mapping from HTTP status to
error code: `404` to not-found, `429` to rate-limited, a timeout to
request-timed-out, and anything else to upstream-unavailable. A small milestone,
but every later type depends on its shape.

**README:** the error-code table — each code, its meaning, and the upstream
condition that produces it.

### Milestone 3.2 — `feature/core-service`

Five query records in, five view records out, and the mapping between them:
price matrices flatten into per-coin price lists, Unix millisecond timestamps
become `yyyy-MM-dd` strings under the invariant culture, the English description
is selected out of the localization dictionary, the image URL falls back from
large to small to thumbnail, and per-currency snapshots join price, market cap,
and volume. Failure propagation and missing-identifier detection — a requested
coin absent from the upstream response is a not-found failure, not a silent gap
— also land here.

This is the largest milestone in the roadmap; budget accordingly.

**README:** the core project's row with the query and view type names, and the
documented missing-identifier behaviour.

### Milestone 3.3 — `feature/input-validation`

The shared validators: non-empty scalar, non-empty collection, positive day
count, and a well-formed `dd-MM-yyyy` date. Small, and both hosts consume it, so
it precedes them.

**README:** the validation rules, described as behaviour a user will encounter.

### Milestone 3.4 — `feature/response-caching`

The caching decorator: configurable time-to-live, successes cached and failures
not, keyed per coin and per coin-and-date. Prices and historical series stay
uncached — they change too quickly to be worth it. Tests drive expiry through a
fake clock or the cache itself; no `Task.Delay`.

**README:** the `CoinGecko:CacheSeconds` setting, its default, and which
operations it affects.

### Milestone 3.5 — `feature/http-resilience`

Retry on `429` with `Retry-After` honoured in both its delta and absolute-date
forms, a bounded attempt count, and constant backoff. Lives in the composition
project, so the resilience packages stay out of the core layer.

**README:** rate-limit behaviour — that retries happen automatically, and when a
rate-limited failure still reaches the caller.

### Milestone 3.6 — `feature/composition-project`

The registration extension: read the API key, fail fast with an actionable
message when it is absent, wire the typed `HttpClient` with the resilience
pipeline, register the undecorated service under a key, and resolve the
interface to the caching decorator.

**README:** the exact error message shown when the key is missing, and the
`dotnet user-secrets set` command that resolves it.

## Phase 4 — Hosts

### Milestone 4.1 — `feature/cli-host`

Argument parsing, the runner — with its output and error writers injected so
tests assert on strings rather than the console — output formatting, the `--json`
flag, the usage message, and the exit codes: `0` on success, `1` on a usage,
validation, or service failure, and `130` on cancellation. The program entry
point composing it all follows.

**README:** the full CLI section — how to invoke it, the five commands with
argument tables and worked examples, the `--json` flag, and the exit-code table.

### Milestone 4.2 — `feature/rest-api-host`

The five routes, the mapping from service result to HTTP result (`404`, `429`,
`504`, `502`, and `500`), validation failures returned as `400` ProblemDetails,
the health endpoint, the OpenAPI document, the Scalar UI gated to Development,
and the `appsettings` files.

**README:** the API section — how to run it, the route table, the ProblemDetails
contract, and where to find the OpenAPI document, the Scalar UI, and the health
check.

### Milestone 4.3 — `feature/api-integration-tests`

The eleventh project, `CryptoStuff.Api.IntegrationTests`, held back from
Milestone 1.2 until there was a real dependency for it to exercise. A web
application factory over the API with a fake CoinGecko client substituted,
asserting real status codes and JSON response bodies end to end. This is the
first point at which the whole stack runs together.

**README:** final pass — the integration-test project row, a note that the suite
needs neither an API key nor network access, and a read-through of the whole
document for drift accumulated across fifteen milestones.

## Phase 5 — Persistence and watchlists

### Milestone 5.0 — `feature/persistence-efcore-rules`

Import the `persistence-efcore` overlay from the `claude-rules` repo before any
persistence code exists, so every later milestone is written and reviewed
against it. Audit the current rule set with `sync.ps1 -Check` first, sync with
`-Add workflow-agent-review-solo,persistence-efcore`, add the overlay's
`@import` to `CLAUDE.md`, update the sync command recorded there to name both
overlays, and re-run `-Check` to confirm the new set is in sync. Rules only, so
there is no red step.

**README:** none — the rule set is contributor tooling, documented in
`CLAUDE.md`.

### Milestone 5.1 — `feature/write-contracts`

The write-side additions to the result contract: the `Conflict`,
`RuleViolated`, and `PreconditionFailed` error codes, an optional detail message
on a failure, and a non-generic `ServiceResult` for operations with nothing to
return. The generic result moves to `ServiceResultOfT.cs`, following ASP.NET
Core's naming. Both hosts map the new codes — `409`, `422`, and `412` in the API,
a message each in the CLI — and prefer a failure's detail over the fixed text
when one is present. Every existing call site keeps compiling unchanged.

**README:** the error-code table, with `NotFound` broadened to cover a missing
persisted record, and the REST status table.

### Milestone 5.2 — `feature/watchlist-domain`

The watchlist entity — a name and an ordered, distinct list of coin ids — its
repository interface, and the watchlist service: list, get, create, rename,
delete, add a coin, remove a coin, and price the watchlist. A duplicate name is
a `Conflict`, including when a concurrent save loses the race; a coin CoinGecko
doesn't know is a `RuleViolated` with a detail naming it; adding a coin twice or
removing an absent one is a no-op. Pricing reuses `GetPricesAsync`, and an empty
watchlist makes no upstream call. Shared name and id validators land here, ready
for portfolios. Tests use a hand-written in-memory repository; no EF yet.

**README:** the core project's row lists the watchlist types.

### Milestone 5.3 — `feature/sqlite-persistence`

The twelfth and thirteenth projects. `CryptoStuff.Persistence` holds the
`DbContext`, the watchlist mapping, the repository, translation of SQLite
unique-constraint and concurrency failures into a persistence conflict, a
migrate helper that creates the database directory, the design-time factory,
and the `InitialCreate` migration. `CryptoStuff.Persistence.IntegrationTests`
exercises it against real SQLite, using a temporary database file per test;
its test helper deletes each test's file on dispose and, once at the start of
each run, sweeps files more than a day old left by a crashed run. Also the
`dotnet-ef` local tool manifest and the `.editorconfig` section marking
`Migrations/` as generated code.

Tests assert through a fresh context so the change tracker cannot mask a missing
write: round trips keep coin order, a case-only duplicate name is a conflict,
ids are not reused after a delete, and the model has no pending changes — the
guard against a forgotten migration. Confirm the committed migration files are
LF, not just the working copy.

**README:** the two project rows, the dependency map, and a contributor note on
adding a migration.

### Milestone 5.4 — `feature/persistence-composition`

Wire persistence into both hosts. `AddCryptoStuff` resolves the connection
string — the configured value, or the per-user default path, failing fast with
an actionable message when no application-data folder exists — and registers the
scoped context, repository, and service. A migrate extension runs before either
host serves anything: the API before it starts listening, the CLI before it
runs a command that uses the database, exiting `1` if the database cannot be
opened or migrated. The CLI builds its provider with scope validation on and
resolves from a scope. The API integration-test factory gives each test its own
temporary database file, so the existing suite now runs against a migrated
database. Measure the CLI's added start-up cost here.

The measurement found that migrating before every command added about 640 ms
per CLI run (median 176 ms to 817 ms, Release, Windows), almost all of it EF
Core's cold start rather than the migration check itself (about 28 ms). The
maintainer therefore moved the scope in Milestone 5.5: the CLI migrates only
before database-backed commands, and the CoinGecko-only ones skip migration and
EF Core start-up entirely.

**README:** a data-storage section — the default path on each OS, how to
override it, and that migrations run automatically — and the new exit-code `1`
cause.

### Milestone 5.5 — `feature/watchlist-cli`

The `watchlist` command family: `list`, `create`, `show`, `rename`, `delete`,
`add`, `remove`, and `prices`, with text and `--json` output. A
behaviour-preserving refactor comes first, extracting the runner's output and
argument helpers so each command family can live in its own class while the
existing CLI tests pass untouched. The CLI also stops migrating before every
command: it migrates only before commands that use the database, as decided
after Milestone 5.4's start-up measurement.

**README:** the watchlist rows in the CLI command table.

### Milestone 5.6 — `feature/watchlist-api`

The `/watchlists` routes, returning `201` with a `Location` header on create and
`204` on delete; adding and removing a coin are idempotent `PUT` and `DELETE`
on `/watchlists/{id}/coins/{coin}`. A refactor comes first, extracting the
endpoint validation, result mapping, and OpenAPI metadata helpers so the new
route group can share them. Integration tests run the whole flow against real
SQLite, including `409`, `404`, `422`, and `400` responses.

**README:** the watchlist routes in the API table, with request-body examples.

## Phase 6 — Portfolio ledger

### Milestone 6.1 — `feature/portfolio-ledger`

The portfolio — a name, a fixed vs_currency, a cost-basis method, and a version
— and its transactions: buy or sell, a coin, a positive quantity, a
non-negative unit price, an optional fee, and a UTC timestamp. The invariant:
replaying a portfolio's transactions in time order, with an insertion sequence
breaking ties, never takes a coin's holding below zero. It is checked on every
add, edit, and delete, because deleting an earlier buy or moving a sell earlier
can break a later transaction. A breach is a `RuleViolated` naming the coin and
date. Future-dated transactions are rejected through `TimeProvider`.

**README:** the core project's row lists the portfolio types.

### Milestone 6.2 — `feature/portfolio-persistence`

The portfolio and transaction mappings, the `AddPortfolios` migration, cascade
delete, and the version as a concurrency token. Integration tests prove a stale
version is a conflict and that decimal amounts round-trip exactly.

**README:** the data-storage section, if the schema change needs a note there.

### Milestone 6.3 — `feature/cost-basis-methods`

Average cost and FIFO as two implementations of one cost-basis strategy, each
reducing one coin's ordered transactions to a position: quantity held, remaining
cost basis, and realized profit and loss. Fees add to cost on a buy and reduce
proceeds on a sell. Tests pin worked examples where the two methods diverge, a
sell spanning several FIFO lots, a full exit followed by a new buy, and average
cost returning to exactly zero with the quantity.

**README:** how each cost-basis method works, with a worked example.

### Milestone 6.4 — `feature/portfolio-valuation`

Valuation: one `GetPricesAsync` call for the open positions — none when nothing
is held — joined with the cost-basis positions to give market value, cost basis,
and unrealized and realized profit and loss per coin and in total. Core does no
rounding.

**README:** what each valuation figure means.

### Milestone 6.5 — `feature/portfolio-cli`

The `portfolio` command family, including `portfolio tx add`, `edit`, and
`delete`, the `--fee` option, and `portfolio value`. Numbers and timestamps are
parsed under the invariant culture.

**README:** the portfolio rows in the CLI command table.

### Milestone 6.6 — `feature/portfolio-api`

The `/portfolios` routes, the transaction sub-resource, and the valuation route.
Portfolio responses carry an `ETag`; writes honour an optional `If-Match`.
Integration tests cover an oversell (`422`), a stale `If-Match` (`412`), and a
concurrent write (`409`).

**README:** the portfolio routes and the `ETag` contract.

## Phase 7 — Price alerts

### Milestone 7.1 — `feature/price-alerts`

The price alert — a coin, a vs_currency, a direction, a positive threshold, a
state, and when and at what price it last triggered — and the alert service.
An alert is met inclusively: at or above the threshold for `above`, at or below
it for `below`. Triggering moves it from armed to triggered; re-arming moves it
back, and re-arming an armed alert is a `Conflict`. Editing the direction or
threshold re-arms it. Creation validates the coin and currency together.

**README:** the core project's row lists the alert types.

### Milestone 7.2 — `feature/alert-persistence`

The alert mapping, the `AddPriceAlerts` migration, a query for armed alerts, and
the version token, with integration tests.

**README:** the data-storage section, if the schema change needs a note there.

### Milestone 7.3 — `feature/alert-evaluator`

The single evaluator both hosts use: load the armed alerts, fetch every needed
coin and currency in one `GetPricesAsync` call — none when nothing is armed —
trigger each alert that is met, timestamped through `TimeProvider`, and report
what triggered. An upstream failure leaves every alert armed and propagates; an
alert changed concurrently is skipped until the next run.

**README:** how and when alerts are evaluated.

### Milestone 7.4 — `feature/alert-cli`

The `alert` command family, including `rearm` and `check`, which runs the
evaluator once and prints what triggered.

**README:** the alert rows in the CLI command table, and a note that continuous
evaluation happens only in the API host.

### Milestone 7.5 — `feature/alert-api`

The `/alerts` routes, `POST /alerts/{id}/rearm`, `POST /alerts/check`, and the
background service that runs the evaluator on a `PeriodicTimer` driven by
`TimeProvider`. Each tick runs in a fresh scope, logs each trigger, and catches
every failure so one bad tick cannot stop the host. The interval comes from
`Alerts:EvaluationSeconds`, defaulting to `60` and validated at start-up like
`CoinGecko:CacheSeconds`. Unit tests drive the timer through a fake clock; the
integration-test factory removes the background service so tests stay
deterministic.

**README:** the alert routes, the `Alerts:EvaluationSeconds` setting, and what a
triggered alert looks like.

## Phase 8 — Second market data provider

### Milestone 8.1 — `feature/provider-neutral-text`

Wording only, with no change in behaviour: every message, log text, comment,
test name, and README passage that says CoinGecko where it means whichever
provider is selected says "the market data provider", or in a test name
`Upstream`, as the alert evaluator's tests already do. Text about CoinGecko
itself keeps the name: its API key and the message for a missing one, its
ids, its endpoints, the `CoinGecko` configuration section, and its client
project. It comes first and alone because it touches many files and changes
nothing a user can do, so the milestones after it diff cleanly against it.

The places a search finds today:

- **Messages and log text:** the rate-limit, timeout, and unavailable messages
  in both hosts, the CLI's unpriced-coin line in portfolio output, and the
  background service's unpriced-alert log.
- **Comments:** `Program.cs` on what the readiness probe does not call;
  `AlertCheckRateLimit`, `AlertEndpoints`, and
  `AlertEvaluationBackgroundService`; `PortfolioEndpoints`; and the CLI's
  `CliOutputFormatter` and `PortfolioOutputFormatter`.
- **Tests:** nine method names in the Core unit tests of the alert, portfolio,
  and watchlist services, and a fixture string in the CLI's
  `AlertFailureTests`. Renaming a test changes nothing it checks. The twelve
  method names in `CryptoStuff.Api.IntegrationTests` that say CoinGecko keep
  it: those tests run the CoinGecko adapter itself, over a fake client, so
  the name is about CoinGecko.

That list is a starting point, not the test. The milestone is done when a
search for "CoinGecko" outside `CryptoStuff.CoinGecko` and its tests leaves
only text about CoinGecko itself, plus the doc comments in Core and Composition
that describe the one adapter there is: those change in Milestones 8.6 and
8.7, which add the second. Host tests quote the messages, so they change
first.

**README:** the same rule, among others in the quoted messages under Error
codes, Unpriced coins, Check rate limit, the REST status tables, the CLI's
command table and exit codes, the readiness probe's paragraph, and the prose
of Upstream metrics.

### Milestone 8.2 — `feature/unsupported-error-code`

`ServiceErrorCode.Unsupported`, for an operation the selected provider cannot
serve, carrying a detail that names the provider. The API maps it to `501`
ProblemDetails, and the developer-data route's OpenAPI metadata lists that
response, beside the `401` every protected route lists; the CLI prints a
message and exits `1`. Nothing produces `Unsupported` yet, so tests drive the
host mappings directly, as Milestone 5.1's did.

**README:** the error-code table and the REST status table gain `Unsupported`.

### Milestone 8.3 — `feature/negative-price-guard`

Core drops an amount below zero from a coin or token price result, so the
coin or token comes back without an amount in that currency, as the contract
already allows for a currency the provider does not quote it in. Zero stays a
price. The rule sits at one point both providers' results pass through: a
decorator over `ICryptocurrencyService` beside the caching one is the
candidate, since each provider's service is registered beneath it, and the
milestone opens by confirming that placement with the maintainer. Market
charts and coin detail are shown, not computed from, and are left alone.

Tests cover a negative amount dropped for a coin and for a token, zero and
positive amounts kept, the same coin's other currencies kept, and a failed
result passed through unchanged. The valuation and the alert evaluator already
treat a coin without an amount as unpriced, which their existing tests pin.
The registration is test-driven too: a Composition unit test fails until the
guard is in the chain `ICryptocurrencyService` resolves to. Four existing
Composition tests expect the resolved service to be the caching decorator
itself: one asserts its exact type, and the three on the cache duration read
that duration from it by reflection. All four change if the guard wraps the
cache and stand if the cache wraps the guard, which is part of what confirming
the placement decides.

**README:** Unpriced coins and alert evaluation — a price below zero counts as
no price.

### Milestone 8.4 — `feature/coinmarketcap-client`

The fourteenth and fifteenth projects, `CryptoStuff.CoinMarketCap` and
`CryptoStuff.CoinMarketCap.UnitTests`, added with plain `dotnet sln add`. The
client interface; the options — base address
`https://pro-api.coinmarketcap.com` and the `X-CMC_PRO_API_KEY` header; a
response contract carrying success, HTTP status code, a timeout flag, a
no-response case with neither a status code nor the flag, and CoinMarketCap's
own `status.error_code` and `status.error_message`, so the service can tell
one refusal from another; and the wire types for
`v3/cryptocurrency/quotes/latest`, `v2/cryptocurrency/info`, and
`v3/cryptocurrency/quotes/historical`. Slugs and currencies are comma-joined
and percent-encoded, and quote requests send `skip_invalid=true`, so an
unknown slug is missing from the response instead of failing the call.

The client counts each call on `cryptostuff.upstream.requests`, as
`CoinGeckoClient` does: `provider` is `coinmarketcap`, `endpoint` is one of
the three paths above or `other`, never a URI carrying slugs or dates, and
`outcome` takes the values `CoinGeckoClient` already uses.

The fake `HttpMessageHandler` harness and the recording meter factory are
copied from `CryptoStuff.CoinGecko.UnitTests` rather than shared. The harness
would have two consumers; the meter factory already has three copies, in the
CoinGecko, Composition, and Core unit tests, and this is its fourth. A shared
test library is still left out: it would be a new project and would pull three
existing test projects into this phase. Tests cover the key header, the
encoding, the happy path for each endpoint, an HTTP failure with
CoinMarketCap's error code and message captured, malformed JSON, an empty body,
a timeout distinguished from caller-initiated cancellation, a connection
failure reported as no response rather than thrown, and the request counter's
tags for each endpoint and outcome. No test performs real network I/O. The
wire types follow CoinMarketCap's documentation; Milestone 8.7's live run is
where they meet real responses.

**README:** the Projects section — a `CryptoStuff.CoinMarketCap` row in the
project table, with `CryptoStuff.CoinMarketCap.UnitTests` in its Tests column
and the project count above the table raised to seven; its node and edges in
the dependency diagram; and its row in "Inside the other projects" — and the
Configuration section, which lists the CoinMarketCap endpoints consumed beside
CoinGecko's.

### Milestone 8.5 — `feature/coinmarketcap-id-mapping`

The translation between application ids and CoinMarketCap's: a coin id to a
slug, which is the id itself unless the override table lists it; a slug in a
response back to the id that was requested; and a CoinGecko platform id to a
CoinMarketCap platform for token queries, for the platforms the table lists.
An unlisted platform is `NotFound`. The coin overrides are seeded from the
largest coins by market cap whose ids differ, checked against CoinMarketCap's
`v1/cryptocurrency/map`, which costs no credits, when the milestone is
implemented. Tests pin each override in both directions, the identity fallback,
an unlisted platform, and a guard that no two ids map to one slug.

As implemented, the overrides were checked against coinmarketcap.com's pages
and CoinGecko's keyless public API instead: the map endpoint needs a
CoinMarketCap key, and none was available before Milestone 8.7. Milestone
8.7's live run is the first check against CoinMarketCap's API itself.

**README:** how ids are translated, and how to add an override.

### Milestone 8.6 — `feature/coinmarketcap-service`

The CoinMarketCap `ICryptocurrencyService`, honouring every remark on the
contract:

- **Prices** make one `quotes/latest` call per currency, because Basic converts
  to one currency per call, with every coin in each. Currencies go out upper
  case and come back lower case. A coin missing from a response fails the
  whole call `NotFound`. A currency CoinMarketCap rejects leaves the coins
  without an amount in it, told apart from other `400`s by the parameter the
  error names. When every requested currency is rejected, no call has said
  whether the coins exist, so one more call, in `USD`, settles it: `NotFound`
  if any coin is missing from it, and otherwise the coins come back with no
  amounts. A failure in any one call fails the result, and a query naming no
  coins makes no call. The service applies no rule of its own to a price below
  zero: Milestone 8.3's guard sits above every provider.
- **Token prices** translate the platform, resolve each address through
  `info?address=`, and require the resolved coin's contract list to hold that
  address on that platform, otherwise `NotFound`. They are then priced as
  coins are and keyed by the address as requested. Milestone 8.5's platform
  slug names the platform's coin, which BNB Smart Chain and opBNB share, so
  the check also needs the platform's name, which the Milestone 8.4 wire type
  does not yet read, to tell those two apart.
- **Market chart** makes one `quotes/historical` call at daily interval over
  the requested days, giving the price, market-cap, and volume series. It
  returns fewer points than CoinGecko's hourly granularity for 2 to 90 days,
  but the view's dates are whole days already. A range deeper than Basic's
  year of daily history fails as a plan refusal does, below.
- **Coin detail** takes the description and logo from `info`, and a snapshot
  for each configured detail currency — `usd` by default, one call each — from
  `quotes/latest`. Its id is the application's id, not the slug.
- **Developer data** fails `Unsupported`, naming CoinMarketCap, with no
  upstream call.
- **Errors** map `429` to `RateLimited`, a timeout to `RequestTimedOut`, and
  everything else — the `401`, `402`, and `403` plan refusals, any `5xx`, and
  a request that got no response at all — to `UpstreamUnavailable`.
  CoinMarketCap answers a bad argument with `400`, never `404`, so `NotFound`
  arises only from the missing-coin and address checks above.

Core's doc comments stop describing one adapter: `ICryptocurrencyService`'s
summary no longer names CoinGecko's service as the implementation, and
`ServiceErrorCode.NotFound`'s no longer says the provider returned `404`,
which CoinMarketCap never does. `KnownCoinPrices`' remarks say the same of
"the adapter" without naming CoinGecko, so Milestone 8.1's search does not
find them; they are corrected here.

As implemented, `quotes/historical` takes only CoinMarketCap's numeric id, as
Milestone 8.4's client documents, so the market chart first looks the id up
with one `quotes/latest` call in `USD`, and a range deeper than 365 days fails
before any call rather than after Basic refuses it. An address `info` rejects
with a `400` naming the `address` parameter is `NotFound`, as an unknown
address should be, and so is a `quotes/latest` answer whose `400` names the
`slug` parameter, which `skip_invalid=true` should prevent but which would
otherwise turn an unknown coin into an outage. The token check matches the platform by its coin's slug alone: the
opBNB limit is accepted for now, and the platform's name is left for when
Milestone 8.7's live run shows what the wire carries. The service takes a
`TimeProvider` for the chart's end and a `CoinMarketCapServiceOptions` for the
detail currencies, which Milestone 8.7 binds from configuration.

The largest milestone of the phase; budget accordingly.

**README:** how CoinMarketCap's answers differ from CoinGecko's — the detail
currencies, the daily series, the history depth, and unsupported developer
data.

### Milestone 8.7 — `feature/market-data-provider-switch`

Composition reads `MarketData:Provider`, defaulting to `coingecko` and failing
fast, listing the accepted values, on any other. It registers the selected
provider's typed `HttpClient` — with `RateLimitRetryHandler` and the same
timeout — and its service under the existing undecorated key, so the
decorators and everything above them are unchanged. The handler takes the
provider's name as a constructor argument for its `provider` tag, where it
reads `CoinGeckoClient.ProviderName` today. Only the selected provider's
key is required; a missing `CoinMarketCap:ApiKey` fails fast with a message
mirroring the CoinGecko one. `CoinMarketCap:DetailCurrencies` is read and
validated at start-up, and `CoinGecko:CacheSeconds` becomes
`MarketData:CacheSeconds`, in `appsettings.json` too. CoinMarketCap's `429`
carries no `Retry-After`, and its per-minute window outlasts three 2-second
retries, so a burst still surfaces as `RateLimited`; the handler is not tuned
for it. Composition's doc comments, which describe a CoinGecko-backed service,
are widened to the selected provider.

Composition unit tests resolve the decorated service under each provider,
reject an unknown provider, demand only the selected provider's key, and
check that requests and retries are recorded under the selected provider's
name. The API and CLI unit tests substitute `ICryptocurrencyService` and stay
as they are. `CryptoStuff.Api.IntegrationTests` substitutes `ICoinGeckoClient`
and runs `AddCryptoStuff` for real, so it passes through the rewritten
registration under the default provider and must stay green with its tests
unedited. It gains no CoinMarketCap variant: Composition's unit tests cover
the selection, and the live run below covers the adapter.
`test/container-smoke.sh` stays as it is too, running under the default
provider. Two comments that say a host needs a CoinGecko API key become true
only of the default provider and are reworded to the selected provider's key:
the `Dockerfile`'s header, and `DesignTimeCryptoStuffDbContextFactory`'s
summary in Persistence.

Before the merge, run every CoinGecko-backed CLI command, plus
`watchlist prices`, `portfolio value`, and `alert check`, against the real
CoinMarketCap API with a Basic key, and record the results in the handoff
summary. It is the one point where the adapter meets the real wire format,
which no test exercises; any difference is fixed in the Milestone 8.4 and 8.6
types on this branch.

Milestone 8.6 left these questions for that run to settle:

- **The `400` message.** Does CoinMarketCap word a rejected argument as
  `Invalid value for "<parameter>"`? `RejectsParameter` matches any message
  quoting the parameter's name, which is looser than that form. Tighten it
  once the real wording is known.
- **All-unknown slugs.** Does `quotes/latest` with `skip_invalid=true` answer a
  request whose slugs are all unknown with an empty list, or with a `400`
  naming `slug`? The reader reads either as an unknown coin.
- **`info?slug=` keys.** Is the answer keyed by slug or by numeric id? The
  service matches by slug, so either works, but the wire type's remarks should
  say which.
- **`quotes/historical`.** Check the answer's shape, whether `count` is
  honoured, and whether Basic serves a 365-day range starting exactly a year
  back, as the 365-day boundary assumes.
- **The platform name.** Find where it is on the wire, so opBNB can be told
  apart from BNB Smart Chain.
- **Credit cost.** With one unknown coin among n tracked coins,
  `KnownCoinPrices`' coin-by-coin retry makes up to n + 1 `quotes/latest`
  calls per currency on every lookup, where a lookup with no unknown coin
  makes one. The README's credit figures for rate limiting and alert
  evaluation should allow for it. The burst can also exceed Basic's
  per-minute window and end the lookup `RateLimited`, the very outcome
  `KnownCoinPrices` exists to avoid, so the run should check whether it does.
  If so, avoid the retry instead of documenting it: the adapter could tell
  the known coins from the unknown ones out of the answer it already holds.

**README:** Prerequisites — which upstream key is needed, now that it depends
on the provider; the configuration section — the provider setting, the
CoinMarketCap key and its `dotnet user-secrets set` command, the detail
currencies, and the sentence fixing what "CoinGecko API key" and a bare "API
key" mean, extended to "CoinMarketCap API key"; the renamed cache setting
wherever it is named, in Caching and in the CLI's exit codes; the registration
section; rate limiting — each command's credit cost and the per-minute window;
Upstream metrics — `coinmarketcap` among the `provider` values,
CoinMarketCap's client as a recorder of requests, and its endpoint templates;
the Container image section — `MarketData__Provider`, and that the upstream
key to supply is the selected provider's; and alert evaluation — that the
default `Alerts:EvaluationSeconds` of 60 overspends Basic's 15,000 credits a
month, and what to raise it to: about 180 seconds for each distinct alert
currency before any other use.

As implemented, the live run settled Milestone 8.6's questions this way:

- **The `400` message.** CoinMarketCap words a rejected argument
  `Invalid value for 'slug': 'notacoin'`, with single quotes, and sometimes
  sends `error_code` as the string `"400"`, which the reader already accepts.
  `RejectsParameter` now matches the prefix `Invalid value for '<parameter>'`
  alone, and a plan refusal such as `Your plan is limited to 1 convert
  options` is pinned as no rejected currency.
- **All-unknown slugs.** `skip_invalid=true` is ignored for slugs, on the v1,
  v2 and v3 endpoints alike: any unknown slug fails the whole call with that
  `400`, naming the first unknown slug alone, and so do all-unknown slugs. An
  unknown or malformed address fails `info` with
  `Invalid value for 'slug': 'null'`, so the contract resolver now reads a
  rejected `slug` as a rejected address.
- **`info` keys.** By numeric id, for a slug lookup and an address lookup
  alike; the wire type's remarks say so.
- **`quotes/historical`.** `data["1"].quotes[]`, each with a `timestamp` and
  `quote.USD` holding `price`, `volume_24h` and `market_cap`, as the wire
  types assumed. `count` is ignored: the points fall one a day at midnight
  UTC. A 365-day range is served, and a 366-day one came back too, but the
  365-day boundary stays, since an older start is refused with "Your plan
  allows 12 months of historical access".
- **The platform name.** At `contract_address[].platform.name`, such as
  `BNB Smart Chain (BEP20)` and `opBNB`, both with coin slug `bnb`. The
  platform table now maps each platform to that name, `PlatformSlugs` became
  `PlatformNames`, the coin under `platform` left the wire type, and an
  opBNB address is `NotFound` as a `binance-smart-chain` one.
- **Credit cost.** `quotes/latest` and `info` cost 1 credit a call whatever
  the number of coins, `quotes/historical` 1 per 100 points, and a rejected
  call nothing. But Basic's limit, about 50 uncached calls a minute, counts
  rejected calls: 30 rejected calls then 19 accepted ones met a `429`
  (`error_code` `1008`, no `Retry-After`). The coin-by-coin retry could
  therefore end a lookup `RateLimited`, so it was avoided as planned:
  `CoinPriceQuery` gained `SkipUnknownCoins`, `KnownCoinPrices` sets it and
  asks once, CoinGecko's adapter lists a coin missing from its answer without
  amounts, and CoinMarketCap's drops the slug each rejection names and asks
  again with the rest, at one rejected call, costing no credit, per unknown
  coin.

The run also found that CoinMarketCap matches an address only in the case it
stored it in: USDT and USDC on Ethereum are stored lower case, so USDC's
checksummed address was rejected, while the opBNB token is stored in
checksum case. The contract resolver therefore asks once more, lower-cased,
for an EVM address with upper-case letters that is rejected. `convert`
accepts a coin's symbol as well as a fiat code, so such a code is quoted in
that coin. `CoinMarketCap:DetailCurrencies` is a comma-separated string, and
a leftover `CoinGecko:CacheSeconds` fails start-up naming
`MarketData:CacheSeconds` rather than being read or silently ignored.

## Phase 9 — Web foundations

### Milestone 9.0 — `feature/web-design-sign-off`

Design only, before any web code exists. The design direction under
[Decisions taken](#decisions-taken) is reviewed against the brief — a
personal console whose first job is to say where your portfolios stand and
whether an alert has triggered — and turned into static mockups of Today,
Coin, and Portfolios, each at phone and desktop width, filled with data
shaped like the API's real answers. The work uses the `frontend-design`
skill where it is available: it is a plugin in the maintainer's
environment, not part of this repo. The mockups are published privately
for the maintainer's approval. Once approved, they are checked in under
`docs/design/`, as their static HTML and a screenshot of each at both
widths, so every later milestone and review compares against the same
baseline, and the approved palette, type, and layout replace the proposed
values in this file. Documentation only, so there is no red step.

**README:** none — nothing a user can run changes, and this file points
contributors to `docs/design/`.

### Milestone 9.1 — `feature/web-host-skeleton`

The sixteenth to eighteenth projects — `CryptoStuff.Web`,
`CryptoStuff.Web.UnitTests`, and `CryptoStuff.Web.IntegrationTests` — added
with plain `dotnet sln add`, the web project from `dotnet new web` with
`AddRazorPages()`. It reads `PathBase`, as the API does. The page shell: the
navigation rail, which becomes a bottom bar on a phone, the design direction
as CSS custom properties, Recursive served from `wwwroot`, and a Today page
holding only an empty state until Milestone 11.5. The navigation holds
Today's entry alone, so that nothing in it leads nowhere: Market, Watchlists,
Portfolios, and Alerts each gain theirs with the milestone that builds the
screen. The integration-test project is licensed from the start by the real
browser its first test drives.

`CryptoStuff.Web.IntegrationTests` starts with the Playwright layout check
and its page-coverage guard, the web host on a real local port. Its red step
is the check failing against the shell before the shell's phone layout
exists. CI installs and caches Chromium on both operating systems, and the
developer's one-time browser install is documented. Unit tests cover the
shell's navigation, which marks the current screen for assistive technology
as well as visually.

**README:** the Projects section — `CryptoStuff.Web`'s row, with its two test
projects, the project count raised, and its node in the dependency diagram,
reaching the API over HTTP rather than by a project reference; how to run the
web UI; the browser install the layout check needs; and that the web UI is
not to be exposed beyond the local machine.

### Milestone 9.2 — `feature/web-api-client`

The typed client for the API, its base address and key read from
`CryptoStuffApi:BaseAddress` and `CryptoStuffApi:ApiKey` — user secrets
locally, environment variables in deployment — failing fast at start-up,
with a message in the other hosts' style, when either is missing. The web
project's wire types for every view the API returns, read with the API's
JSON conventions: enumerations as their lowercase tokens, timestamps in UTC
ending `Z`. A failed answer becomes the error code its status maps to, or
one of the web project's own: the API unreachable, the API key rejected, or
the request invalid. ProblemDetails' `detail`, a validation failure's field
errors, `Retry-After`, and a portfolio's `ETag` are carried along, and every
method takes a `CancellationToken`. The status line arrives, fed by
`GET /health/ready`.

Unit tests drive the client through a fake `HttpMessageHandler`: the key
header; each route's path and query encoding; each status to its error code,
including the `401` the API answers before any route runs; field errors;
`Retry-After`; the `ETag` read and `If-Match` sent; an empty or malformed
body; cancellation; and the API unreachable. They also cover the status
line's three states: ready, database not ready, and API unreachable.
`CryptoStuff.Web.IntegrationTests` gains the contract tests: the real API in
the same process, as the decision on wire types describes, and one call per
route reading a real answer into the wire types. From here on, the layout
check fakes the API behind this client's `HttpMessageHandler`.

**README:** how to run the web UI beside the API, and the configuration it
reads, with the message shown when either setting is missing.

### Milestone 9.3 — `feature/web-formatting`

Shared presentation. An `<amount>` tag helper writes a figure in the
accounting style — grouped, to two decimals or, below one, to four
significant digits, which tell prices apart, a loss red and in parentheses, the
currency code after it — the same whatever the server's culture. Quantities
show their significant decimals and no trailing zeros, and timestamps show
in UTC, labelled. Each error code, and each of the web project's own
failures, has its sentence. The API's detail takes its place for `Conflict`,
`RuleViolated`, and `Unsupported`, where only the API knows the reason; its
other details are written for its clients and give no next step. A failure
records whether the request was a write, so that its sentence says what became
of the change. Partial views give a problem panel, which lists an invalid
request's field errors, and an empty state that invites the next action. The two-line row every table uses
on a phone lands here as a shared style with its `row` and `cell` roles;
Milestone 10.1's price grid is its first user, and the first to put it under
the layout check. A row's third line, totals, a row's actions, and the
54 rem variant come with the screens that need them.

Tests cover zero, a loss, a large figure, many decimals, a price far below
one, a server culture that groups differently, each error code's sentence,
and a detail from the API shown in place of the fixed text for the codes that
take it.

**README:** how the web UI writes figures and times.

## Phase 10 — Market data screens

### Milestone 10.1 — `feature/web-price-lookup`

The Market screen. Prices for the coins and currencies entered show as a
grid of coins by currencies, which on a phone shows one currency at a time
with a switch between them. Token prices take a platform and contract
addresses, in any letter case. Each lookup is a `GET` form, so a result has
an address that can be bookmarked; with htmx, only the result is swapped.
htmx's pinned file and the check telling an htmx request apart arrive here,
with their first use. A coin the provider does not know is `NotFound`, and
its sentence says ids are the provider's own, such as `bitcoin`.

Page-model tests cover the grid's columns per currency, a coin without an
amount in one currency, each failure's sentence, and the partial answered to
htmx against the full page answered otherwise. Markup tests prove both forms
work without htmx. The layout check gains the screen, with long ids and
large figures.

**README:** the Market screen, and the upstream calls each lookup makes.

### Milestone 10.2 — `feature/web-coin-page`

The Coin screen, at `/coins/{coin}` and from any coin field: name, symbol,
image, and description; market data per currency — price, market cap, and
volume; and developer activity on a date picked, defaulting to yesterday in
UTC. The provider's description may carry HTML, which is written as text and
never rendered as markup. Under CoinMarketCap, developer data's `Unsupported`
says the provider does not offer it, and the rest of the screen is
unaffected.

Tests cover an absent image, description, or market data; a description
holding markup, shown as text; developer data with every field absent;
`Unsupported`; and an unknown coin.

**README:** the Coin screen.

### Milestone 10.3 — `feature/web-price-chart`

The price chart on the Coin screen, over 7, 30, 90, or 365 days — the
deepest range both providers' plans serve. Plain C# computes the geometry:
it scales the dates and prices into the plot, places ticks on round numbers,
at two densities for the narrow and the wide chart, and builds the path. The
`<price-chart>` tag helper draws it as SVG, with HTML axis labels, the
container's width choosing the tick density, and a table of the points for
screen readers.

Tests cover an empty series, one point, a flat series, a series across a
wide price range, ticks on round numbers at both densities, and the tag
helper's markup through `ProcessAsync`.

**README:** the chart's ranges, and that each view of it calls the provider,
uncached.

## Phase 11 — Stored features

### Milestone 11.1 — `feature/web-watchlists`

The Watchlists screen: create, rename, and delete watchlists; add and remove
coins in place; and prices in a chosen currency, with a button to refresh
them. Deleting asks first — on a
confirmation page without JavaScript, in place with htmx. A duplicate name's
`Conflict` and an unknown coin's `RuleViolated` show at the field. Coin
fields from here on suggest the ids already in watchlists, portfolios, and
alerts, since the API has no coin search, and the Coin screen gains "Add to
watchlist". The antiforgery header for htmx requests not made from a form
arrives here, with the first write.

Tests cover each handler's success and each failure it can meet, the
partial answered to htmx against the redirect answered otherwise, an htmx
`POST` without its token refused, the coin suggestions, and the empty state.

**README:** the Watchlists screen.

### Milestone 11.2 — `feature/web-portfolio-ledger`

The Portfolios screen's ledger: create a portfolio with a name, currency, and
cost-basis method; update its name and method; delete it; and record, edit,
and remove transactions, each with an optional fee and a time entered in
UTC. Every form carries the portfolio's version, read from its `ETag`, and
every write sends it as `If-Match`. A `PreconditionFailed` reloads the latest
portfolio, says it changed since it was opened, and keeps what was entered so
it can be applied again. A `RuleViolated`, such as an oversell, shows its
detail at the field. On a phone each transaction takes two lines, and tapping
it reveals its actions.

Tests cover each write's success, the `If-Match` sent, `PreconditionFailed`,
`Conflict`, `RuleViolated` with its detail, the entered values kept after a
failure, and the redirect and partial answers.

**README:** the Portfolios screen, and how an edit made against a stale
portfolio is handled.

### Milestone 11.3 — `feature/web-portfolio-valuation`

The valuation, under the ledger and loaded after it: htmx fetches it with
`hx-trigger="load"`, and without JavaScript a link opens it on a page of its
own. Each holding shows its quantity, market value, share of the portfolio
as a bar and a percentage, cost basis, and unrealized and realized profit
and loss; the totals sit over a double rule. Unpriced coins are named and
left out of the totals, and a provider failure leaves the ledger in place
with a sentence saying prices are missing. A button refreshes the
valuation, and changing the cost-basis method shows it under the new one.

Tests cover a fully priced portfolio, an unpriced coin, an empty portfolio,
a holding sold to zero, each provider failure, and the allocation bar's
width at 0 and 100 percent.

**README:** the valuation, and the upstream call each load of it makes.

### Milestone 11.4 — `feature/web-alerts`

The Alerts screen. An alert is created with a sentence — "Tell me when
[coin] goes [above or below] [threshold] [currency]" — and the Coin screen
gains "Set an alert", filled in for that coin. Alerts are grouped by state,
and an armed alert awaiting reset says so in words: it waits for the price
to come back past its threshold before it can trigger again. Updating an
alert re-arms it; re-arming and deleting are actions of their own. A lost
race's `Conflict` reloads the alert and says why.

Tests cover each state's wording, each action's success and failures, and
the sentence form's fields read back from a failed submission.

**README:** the Alerts screen.

### Milestone 11.5 — `feature/web-today`

The Today screen: the alerts triggered since your last visit, under the
highlighter, with a cookie remembering when that visit was; each portfolio's
market value and unrealized profit and loss, each loaded on its own so a
slow one holds up no other; and the prices of a watchlist you pin, also
remembered in a cookie, from the Watchlists screen, which gains that action
here. "Check alerts now" calls `POST /alerts/check` and
shows what triggered and what could not be priced; a `429` shows how long to
wait, from `Retry-After`.

The screen refreshes on its own every `Web:RefreshSeconds` seconds, read and
validated at start-up with a message in the style of
`Alerts:EvaluationSeconds`'s: 300 by default, `0` to turn it off, and only
while the tab is visible. A button refreshes it now. One refresh costs one
valuation per portfolio and one watchlist price lookup.

Tests cover the last-visit cookie absent, older and newer than each
triggered alert; the pinned watchlist absent or deleted; the check's
answers, its `429`, and its `Retry-After`; and the refresh setting's
default, its `0`, and each value it rejects.

**README:** the Today screen, `Web:RefreshSeconds`, and what a refresh costs
upstream.

## Phase 12 — Signature chart and delivery

### Milestone 12.1 — `feature/web-chart-overlays`

The Coin screen's chart gains your marks, in pencil and in Recursive's
Casual style: your trades in the coin, from every portfolio valued in the
chart's currency, as dots at their date and unit price, labelled with their
kind and quantity; and your alerts on the coin in that currency as dashed
lines at their thresholds, labelled with their direction and state, a
triggered one with its trigger marked. A threshold beyond the plotted range
is noted at the chart's edge rather than stretching the scale. On a phone
the labels move into a list under the chart, and the dots stay.

Tests cover a trade on the first and on the last day of the range, a trade
outside it, several trades on one day, a portfolio in another currency left
out, a threshold inside and beyond the range, and a triggered alert.

**README:** what the chart draws of yours.

### Milestone 12.2 — `feature/web-container`

A container image for the web UI, from a Dockerfile of its own beside the
API's, pinned to the same SDK tag, and a compose file running the two: the
web UI reaches the API by its service name, the API's port is not published,
the web UI's is published on the host's loopback address only, and the
database lives on a named volume. The container smoke check starts the pair
and checks that Today answers and that its status line reads the API as
ready.

**README:** the Container image section — the web UI's image, the compose
file, the settings each container needs, and what the smoke check covers.
