# Pulso delivery queue

Repository-local tracking is permanent. FIN numbers here are local identifiers,
not Jira issues. Read [the product brief](../product/README.md) and
[acceptance results](POC_PROGRESS.md) before starting. Work in order; split
large scenarios into focused, dependency-ordered leaves here before coding.
Never infer completion from the order or an old Windows checkpoint.

## Active scope

- FIN-9001 Verified Merged: [PR336](https://github.com/Marachert/FinancialAssistant.Host/pull/336)
  actual `8ffe972f5c6de1ffe57caf3ff6b55423d4252c37`, GitHub merged_at
  `2026-12-20T02:29:01Z`, final head `1c4fbfdfd22bbf2673a9ee8501f506c0ced72f48`.
  Five checks green, 2172 tests across 27 projects, clear review and no threads.
  Local 349 repository tests, privacy and link checks passed. No runtime credit.
- FIN-9002 Verified Merged: [PR337](https://github.com/Marachert/FinancialAssistant.Host/pull/337)
  actual `e503008669d33eb556fa14a875373b7a69022794`, GitHub merged_at
  `2026-12-20T12:51:18Z`, final head `62454bdf1835a12e2c2b7e90e2b9829d6a8e2676`.
  Five checks passed, CI 2172/27, no failures/skips; review clear, no threads.
  Ukrainian-first React/TypeScript
  PWA shell with the approved Pulse rings, English option, standalone manifest
  and icons. Test both locales and compact screens. No invented financial data
  on an authenticated screen, no provider calls or caching private API replies.
  [Demo](../../web/pulso/README.md): build, manifest and generated icon checks
  passed. Local Edge checks at widths 320/390/1280 covered both locales,
  navigation, language persistence, motion, reduced motion and WebGL fallback.
  No device installation or real financial input is claimed.
- FIN-9003 Verified Merged: [PR338](https://github.com/Marachert/FinancialAssistant.Host/pull/338)
  actual `ef30996714b26861fb7b2302ee5c2c7c3e34a4a2`, GitHub merged_at
  `2026-12-20T13:06:48Z`, head `6ecd9a2e23e8f363caf383c8b1a16699878fb02c`.
  Five checks green, CI 2173/27, clear review, local Identity 69 and Gateway 81.
  [Linux proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50628615310/job/156222081908):
  denied anonymous access and verified registration, recreation, prior session
  and new login with PostgreSQL. No public deployment.
- FIN-9004 Verified Merged: [PR339](https://github.com/Marachert/FinancialAssistant.Host/pull/339)
  actual `13bbb55cd41dcc6b4dc299f36ee61cbf0571ec44`, GitHub merged_at
  `2026-12-20T18:15:33Z`, head `ffb37794f655a045839379115e73cfc0729d5a52`.
  Five checks passed, CI 2173/27, review clear, no threads. Local Edge CSP,
  npm, privacy and links passed. [Linux proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50661285248/job/156324425679):
  two HTTPS starts with assets and private routes, denial, registration,
  session continuity and new login. Loopback only, not a public VPS.
- FIN-9005 Verified Merged: [PR340](https://github.com/Marachert/FinancialAssistant.Host/pull/340)
  actual `d41bb81888b9b8167f0630787fde304fc43f70f9`, GitHub merged_at
  `2026-12-20T18:29:23Z`, head `1ca15762fac0d35130e110a3c352cb26e3a2a595`.
  Five checks green, CI 2173/27, clear review, no threads. Edge UI smoke,
  npm, 13 documentation tests, privacy and links passed.
  [Linux proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50662817575/job/156329185404)
  verified PWA registration, sign-in, identity, logout and rejected revoked access.
- FIN-9006 Verified Merged: [PR341](https://github.com/Marachert/FinancialAssistant.Host/pull/341)
  actual `6fbc58afc3a435e08bef10f54e8dd6308b85e86a`, GitHub merged_at
  `2026-12-20T18:37:32Z`, head `b98bb45ee98ba6a3b4ed164a04f31347dbc53380`.
  Five checks passed, CI 2173/27, review clear, no threads. Local 349 repository
  tests, TypeScript, Node, Edge resume/late-response checks, privacy and links passed.
  [Linux proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50663784589/job/156332235169)
  confirmed caller-only identity, independent revocation and same-owner return.
  Access complete for the current identity API. Recheck isolation for wallet data.
- FIN-9007 Verified Merged: [PR342](https://github.com/Marachert/FinancialAssistant.Host/pull/342)
  actual `035551d6d031efb63c652c317061ae3dc0d9057c`, GitHub merged_at
  `2026-12-20T18:47:29Z`, head `3b50b19803d77cc29687accd5e7e54dc77a9f97d`.
  Five checks passed, CI 2185/28, review clear, no threads. Local scoped
  Release build, 12 wallet tests, format, privacy and links passed. Full local
  format exited zero with unrelated MSBuild warnings in recommendations.
  Wallet domain only, no runtime acceptance.
- FIN-9008 Verified Merged: [PR343](https://github.com/Marachert/FinancialAssistant.Host/pull/343)
  actual `77a17e3114aa59ca1dcd64d3bc4de8740b51c886`, GitHub merged_at
  `2026-12-21T00:17:17Z`, head `5b8d7a6c961436b5f2ce4eb653482ed1e62c1c54`.
  Five checks passed, 2187/28. Runtime grant finding fixed and resolved
  after green CI; no second bot verdict. Local 349 repository and 14 wallet
  tests, scoped build/format and privacy passed. [Linux proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50699091463/job/156443565538):
  concurrent adds, defaults, owner separation and encrypted restart readback.
- FIN-9009 Verified Merged: [PR344](https://github.com/Marachert/FinancialAssistant.Host/pull/344)
  actual `091ac671ec8b0eb1bc5385e3f9593f6953922800`, GitHub merged_at
  `2026-12-21T00:34:03Z`, head `de0ef93c42b0ced8617da6c194d49048350d4278`.
  Five green checks, 2188/28, review clear. Local 350 repository and 81 gateway
  tests, privacy, API build/format and links passed. [Linux API proof](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50701063305/job/156449822392)
  verified decimal totals, creation, default, isolation, revocation and re-entry.
- FIN-9010 Verified Merged: [PR345](https://github.com/Marachert/FinancialAssistant.Host/pull/345)
  actual `ef06942736fb11c604811e695c71183da74ff6b4`, GitHub merged_at
  `2026-12-21T00:53:35Z`, head `f8d0bc2d8cee93794db50bab5ce8c06bc5e49933`.
  Five green checks, [2195 tests in 28 projects and Linux restart](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50703275149/job/156456850629).
  Consent expiry finding fixed and resolved, latest review clear. Edge verified
  composer, consent, read-only preview, revocation and reconnect with synthetic
  responses. No live bank access, enrollment, spending or automatic posting.
- FIN-9011 Verified Merged: [PR346](https://github.com/Marachert/FinancialAssistant.Host/pull/346)
  actual `3f92ea1ff2e5c82fae772edd4be23ed243447fb8`, GitHub merged_at
  `2026-12-21T08:45:06Z`, head `82532805744fc7fff46630a1956a2dc17096d54c`.
  All five checks green, 2195 tests across 28 projects, review clear.
  [Linux HTTPS client and restart](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50762077158/job/156643693400)
  verified currency and credit reconciliation, duplicate recovery, default and
  isolation. Local npm, privacy, changed links and synthetic Edge flows passed.
- FIN-9012 Verified Merged: [PR347](https://github.com/Marachert/FinancialAssistant.Host/pull/347)
  actual `83565e150c654ffcb65cfdbb63bc764a5c7c88a9`, GitHub merged_at
  `2026-12-21T09:05:08Z`, head `89fc6524838e7671326683e63db5a47e7a600afa`.
  All five checks green, [2196 tests and Linux synthetic mapping restart](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50764992518/job/156653408734).
  Reserved-card review fixed and resolved, re-review clear. Edge verified
  partial preview, cancellation, link and unlink. No live bank activation.
- FIN-9013 Verified Merged: [PR348](https://github.com/Marachert/FinancialAssistant.Host/pull/348)
  actual `06027a80349fb03183688144830a4d0be7cb8e63`, GitHub merged_at
  `2026-12-21T09:17:18Z`, head `d06f1b1a3c9d9965fc546cf14112a299e346d298`.
  Five green checks, [2203 tests and Linux expense preview](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50767252660/job/156660928520),
  review clear. Edge verified signed preview, late responses and cancellation.
- FIN-9014 Verified Merged: [PR349](https://github.com/Marachert/FinancialAssistant.Host/pull/349)
  actual `86104818e2e0d3df5ba7d5f2a03ccfb532791821`, GitHub merged_at
  `2026-12-21T09:31:20Z`, head `cfbfb2eb9ede417bdd4266d984d7ddefc197a435`.
  All five checks green after formatting fix, [2206 tests including 23 Expense](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50769622206/job/156668800131),
  exact-head re-review clear. Wallet attribution retained, no public write.
- FIN-9015 Verified Merged: [PR350](https://github.com/Marachert/FinancialAssistant.Host/pull/350)
  actual `e39c7c5e49d91ab809f6f3826b73d90c896504ae`, GitHub merged_at
  `2026-12-21T16:37:29Z`, head `1e13238108558795180ef0b6e0abf07653b32d3b`.
  Five green checks, [2209 tests and private Linux checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50847181703/job/156934379565),
  exact-head review clear. Internal confirmation and replay, including corrections.
- FIN-9016 Verified Merged: [PR351](https://github.com/Marachert/FinancialAssistant.Host/pull/351)
  actual `675869ae57e33b4143fb89b73c1e5ed127084e50`, GitHub merged_at
  `2026-12-21T16:48:32Z`, head `c26d4b2c7c2d0650f45651caf1ca4c506b5b9c84`.
  Five green checks, [2209 tests and Linux purchase replay](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50849197888/job/156941423375),
  exact-head review clear. Confirmed persistence, conflict and owner isolation.
- FIN-9017 Verified Merged: [PR352](https://github.com/Marachert/FinancialAssistant.Host/pull/352)
  actual `15ba2d387d7c43316a5dec3cc7c100823b3788b1`, GitHub merged_at
  `2026-12-21T17:05:16Z`, head `7dca916ba1b496d11dfc379a51ef46826131890f`.
  Five green checks, [2212 tests and Linux concurrent purchases](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50852399127/job/156952625155),
  exact-head re-review clear after pacing the synthetic suite.
- FIN-9018 Verified Merged: [PR353](https://github.com/Marachert/FinancialAssistant.Host/pull/353)
  actual `51486e4e0999a17e196e84e7e173b83edb12c42c`, GitHub merged_at
  `2026-12-21T17:19:59Z`, head `004dbe621820a737d35e0b113dd41ea8d8153123`.
  Five green checks, [2212 tests and Linux PWA receipt recovery](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50855146674/job/156962040881),
  exact-head review clear. Edge synthetic UI: cancel, edit, reopen, retry and readback.
- FIN-9019 Verified Merged: [PR354](https://github.com/Marachert/FinancialAssistant.Host/pull/354)
  actual `d0b91aae3d9c41f8b95fd728c4a9d9d18d1ab286`, GitHub merged_at
  `2026-12-21T20:37:39Z`, head `76fb73525634412a766fe5d95c2dbcc2b4869710`.
  Five green checks, [2212 tests and Linux browser capture](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50892582143/job/157092352965),
  exact-head review clear. Capture verified, Money remains open.
- FIN-9020 Verified Merged: [PR355](https://github.com/Marachert/FinancialAssistant.Host/pull/355)
  actual `fd2360462dce10ec1c5c675188f665d5652c0388`, GitHub merged_at
  `2026-12-21T20:55:51Z`, head `b2f2575dcb50c0d4649874b2fecc1f3868422413`.
  Five green checks, [2215 tests and Linux browser retry](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50894386608/job/157103421520),
  exact-head review clear. First run stopped before restart; rerun passed.
- FIN-9021 Verified Merged: [PR356](https://github.com/Marachert/FinancialAssistant.Host/pull/356)
  actual `20a4017a72285a6ed7d0b63c1bde0e0e53372976`, GitHub merged_at
  `2026-12-21T21:04:56Z`, head `2afcf03a23b115dc14251c7ee655ddcf5df30b95`.
  Five green checks, [2215 tests and delayed bank preview](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50897634532/job/157109675984),
  exact-head review clear. Local capture stays responsive during preview.
- FIN-9022 Verified Merged: [PR357](https://github.com/Marachert/FinancialAssistant.Host/pull/357)
  actual `6e0e957414f1788fd85dc7ab70b9eb48855da959`, GitHub merged_at
  `2026-12-21T21:19:06Z`, head `bf16641cec431142039df0899ea9994456160f27`.
  Five green checks, [2219 tests and Linux browser restart](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50900121881/job/157118153359),
  exact-head review clear. Income confirmation logic and shared wallet checks.
- FIN-9023 Verified Merged: [PR358](https://github.com/Marachert/FinancialAssistant.Host/pull/358)
  actual `867008dec8d4df004044557b1e3852c5aafd65b3`, GitHub merged_at
  `2026-12-21T23:51:24Z`, head `844dde1f31a57de4b9cb71242914434ca0efe4a0`.
  Five green checks, [2220 tests and Linux income replay](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50904231640/job/157132216655),
  exact-head review clear. Confirmed income survived restart and funded purchases.
- FIN-9024 Verified Merged: [PR359](https://github.com/Marachert/FinancialAssistant.Host/pull/359)
  actual `a6877c1b42dbea873b63f6c21449b99a0489f071`, GitHub merged_at
  `2026-12-22T00:09:59Z`, head `712e6845507336c347f3cf6588ce06a7ae48861f`.
  Five green checks, [2225 tests and Linux PWA income](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50930650794/job/157221880491),
  exact-head review clear. Cancel, edit, retry and single credit verified.
- FIN-9025 Verified Merged: [PR360](https://github.com/Marachert/FinancialAssistant.Host/pull/360)
  actual `ad98d97d945c4a28c8d8e494a5a065bbf5da01a3`, GitHub merged_at
  `2026-12-22T02:14:36Z`, head `0bd96aa34f5b4858228ab3002236d4b5b3d75fe9`.
  Five green checks, [2227 tests and isolated transfer preview](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50950642799/job/157288876511),
  exact-head review clear. The preview did not reserve funds.
- FIN-9026 Verified Merged: [PR361](https://github.com/Marachert/FinancialAssistant.Host/pull/361)
  actual `4a2317376e4f30c6a2a68d70fbee9b404f22b784`, GitHub merged_at
  `2026-12-22T02:40:42Z`, head `69f25c5bc8099b515eae70203849a1cd00dd5cba`.
  Five green checks, [2230 tests and Linux transfer replay and concurrent spend](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50954824308/job/157302825186),
  exact-head review clear. Both legs derive from one receipt.
- FIN-9027 Verified Merged: [PR362](https://github.com/Marachert/FinancialAssistant.Host/pull/362)
  actual `57049904a7765ce29f92751bc5bfaf2684a8a701`, GitHub merged_at
  `2026-12-22T15:04:56Z`, head `54c92a3834743c708e3d35518f97c4b608627c91`.
  Five green checks, [2230 tests and Linux browser transfer retry](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51088481441/job/157751895642).
  Automated review clear on `c7e6a34`; final fixture-only delta inspected,
  no open findings. Both balances and unchanged net verified after a lost reply.
- FIN-9028 Verified Merged: [PR363](https://github.com/Marachert/FinancialAssistant.Host/pull/363)
  actual `78f0dbf59bb854db349bf617a3fc1c818ec3f349`, GitHub merged_at
  `2026-12-22T15:19:58Z`, head `d5c1a3d2e059a40b45a1341cf060cbab6033dc68`.
  Five green checks, [2230 tests and Linux replay](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51091100018/job/157761056660),
  exact-head review clear. The five-hour usage reserve applies across handoffs.
- FIN-9029 Verified Merged: [PR364](https://github.com/Marachert/FinancialAssistant.Host/pull/364)
  actual `6cc234017d9eca2ff74d625750f005b9d9951351`, GitHub merged_at
  `2026-12-22T17:14:33Z`, head `0ac0cf635d3fef83e9430ab9628cd6b441894c01`.
  Five green checks, [2236 tests and Linux loan reconciliation](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51096700576/job/157780669284),
  exact-head review clear. Both loan directions, repayment and isolation verified.
- FIN-9030 Verified Merged: [PR365](https://github.com/Marachert/FinancialAssistant.Host/pull/365)
  actual `880be641b3e2c97cdcd21569171073665b5a2050`, GitHub merged_at
  `2026-12-22T17:38:42Z`, head `dc629bc214ebafd27fdf7ae5956a1dcceadbbc5a`.
  Five green checks, [2236 tests and Linux browser loan retry](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51123222019/job/157874107012),
  exact-head review clear. Personal lending and repayment in the PWA.
- FIN-9031 Verified Merged: [PR366](https://github.com/Marachert/FinancialAssistant.Host/pull/366)
  actual `8151d0cca9aa6a7455e575113abf7cfd187a6114`, GitHub merged_at
  `2026-12-22T18:00:39Z`, head `3c33fd563bac14641cadcb8299cb8c17ec2f6ed6`.
  Five checks passed, 2240/2240 tests, no skips, clear review and no threads.
  Linux verified goal isolation, transfer reconciliation, restart and retirement
  replay; browser verified creation, progress and retirement. Money: 5/10.
- FIN-9032 Verified Merged: [PR367](https://github.com/Marachert/FinancialAssistant.Host/pull/367)
  actual `291bd4568aeda4b169c68ba7f7b1cdd009964e38`, GitHub merged_at
  `2026-12-29T18:59:18Z`, head `dd31c70cb4202e023a0f2d3bef78355bb7b30811`.
  Five checks passed, 2240/2240 tests, no skips, clear review and no threads.
  Browser verified currency selection without conversion or changing the default.
- FIN-9033 Verified Merged: [PR368](https://github.com/Marachert/FinancialAssistant.Host/pull/368)
  actual `9bf3581a0a2f27747f4011cc87b7133f19ba4beb` at `2026-12-30T06:33:35Z`,
  final head `9e8df9f3b2c38da07535731732f88cd51dc9085a`. Five checks green,
  2240/2240 tests. Automated review clear on `5582378`; manually checked
  both follow-ups for compact amounts, reduced motion and diagnostic stages.
  No unresolved threads. Linux browser confirmed signed balances and switching.
- FIN-9034 Verified Merged: [PR369](https://github.com/Marachert/FinancialAssistant.Host/pull/369)
  actual `2b63f85c302e91afa77c81aaec0117d7d93842b9` at `2026-12-30T08:54:09Z`,
  final head `7009c85160395f62f2a3c1bb8f6f0408ae43423f`. Five checks passed,
  2245/2245 tests, clear review, no threads. Linux verified per-currency
  history, saved funds and debt cap. No forecast or guidance acceptance.
- FIN-9035 (Verified Merged, [PR370](https://github.com/Marachert/FinancialAssistant.Host/pull/370)):
  2026-12-31T08:42:50Z cca6a2fc68c2256848335948a29979ed2642eadf,
  head 3814a11b18c565346d8025a7201f0acb1e606bf7. Five green checks,
  2245/2245 tests, clear review, no threads. Bilingual PWA daily reference.
- FIN-9036 (Verified Merged, [PR371](https://github.com/Marachert/FinancialAssistant.Host/pull/371)):
  2026-12-31T09:07:20Z 5d5772238d58cb80b2a11394cee13311a89cb583,
  head 384d135538a5d7a631059a4bdda4e3fc54dacab7. Five green checks,
  2247/2247 tests, clear review, no threads. Planned bills cap the daily
  reference without changing posted balances.
- FIN-9037 (Verified Merged, [PR372](https://github.com/Marachert/FinancialAssistant.Host/pull/372)):
  2026-12-31T09:24:19Z 57a68f75944e8b1fa54734a076aa7bdf43792dc8,
  head 8447e4bf7962a40acd0b59d3fa090fb3a5f2b225. Five green checks,
  2249/2249 tests, clear review, no threads. Optional weekly discipline score.
- FIN-9038 (Verified Merged, [PR373](https://github.com/Marachert/FinancialAssistant.Host/pull/373)):
  2026-12-31T13:30:28Z e0f6c221f8ac5079319f7d626872a3dc8725767d,
  head 014320f873e1a41b614196124468621ec29b6448. Five green checks,
  2250/2250 tests, clear review, no threads. Opt-in in-app reminder.
- FIN-9039 (Verified Merged, [PR374](https://github.com/Marachert/FinancialAssistant.Host/pull/374)):
  2026-12-31T14:59:57Z f2928aab183fde16bbcfaf39d91adb073d5a6f67,
  head 95ac7dfaf0d90237fd39667ac24084dbb1dd6e40. Five green checks, 2250/2250 tests.
  Automated review clear on 91e55aa; inspected final CI and fixture delta,
  no open findings. Live guidance, transfer retry and restart confirmed.
- FIN-9040 (Verified Merged, [PR375](https://github.com/Marachert/FinancialAssistant.Host/pull/375)):
  2026-12-31T23:57:14Z 93cb3ee9bba094cdc12644563ac87d0a8e261449,
  head f206afbfb713ec2cb89a09171b7f0df912f927d1. All five checks green,
  2250/2250 tests, clear review, no threads. Same-tab recovery verified.
- Assistant (Verified Merged): questions, voice and photo draft review.
  - FIN-9041 (Verified Merged, [PR376](https://github.com/Marachert/FinancialAssistant.Host/pull/376)):
    2027-01-01T00:22:15Z 475c18f2de7096ac3289d35f4817b618bcf0f117,
    head b05e813d9deb0bbc2ea9faadc64fbccbcae16a04. Five green, 2250/2250,
    clear review on b48149c, final rollover delta inspected, no threads.
    Bilingual spending questions, chart and per-currency follow-ups verified.
  - FIN-9042 (Verified Merged, [PR377](https://github.com/Marachert/FinancialAssistant.Host/pull/377)):
    2027-01-01T00:54:48Z 99c7bbe16980646e302316aea7f7bd5c1e1994a4,
    head 6d4b75cb19197d88edcb27000936fc924802b146. Five green, 2250/2250.
    Review clear on 007560e, capture-only delta inspected with fault injection.
    Synthetic speech tested in browser. Device support remains owner testing.
  - FIN-9043 (Verified Merged, [PR378](https://github.com/Marachert/FinancialAssistant.Host/pull/378)):
    2027-01-01T02:03:39Z bd08cebc97a74c7bc12f5438a9e821af5c4920b2,
    head 00e5789878b159fb28a9ef1593a53e74c11543c7. Five green, 2250/2250,
    clear review and no threads. Linux verified real OCR on a generated
    receipt, corrected preview and cancellation alongside speech and charts.
- PWA (In Progress): install and reopen on both target phones.
  - FIN-9044 (Verified Merged, [PR379](https://github.com/Marachert/FinancialAssistant.Host/pull/379)):
    2027-01-01T02:21:57Z 0f9a3f845a9d1d72117cb5796ed2ed358efad792,
    head 39a3771b848c21a039cb0da3d03f76d0b51a321c. Five green after format
    retry, 2250/2250, clear review and no threads. Browser checked the gallery
    handoff, a single scan after revalidation, mismatch and typing override.
  - Device installation and physical camera testing remain owner acceptance.
- Recovery (In Progress): prepare and verify isolated Linux backup and restore
  before repeating the journey on the owner's test deployment.
  - FIN-9045 (In Progress, codex/fin-9045-linux-restore-drill): exercise a
    cold backup after restart, refuse a populated destination and verify
    identity, wallet and transaction replay on a different disposable volume.
    Deployment keys, protected off-host copies and owner acceptance remain open.
- Before multi-user exposure, qualify session throughput: private loopback
  calls currently share the Identity per-address rate window. Preserve abuse controls.
- Then follow the remaining user scenarios in POC_PROGRESS.md. First-user testing
  requires owner acceptance, not just a running process.

## Delivery rules

Restore current main, PRs, CI/reviews, checkout, included usage and lock ownership.
One agent PR at a time. Use the matching local key on branch and PR. Require
exact-head green CI, all review channels clear, scoped verification and verified
protected merge before recording completion. No direct main push, force-push or
protection bypass. Record the actual merge and next item locally, then publish
the ledger through a guarded PR. Confluence is deferred until after deployment.
Do not pay for access, invent external status or repeat an uncertain write.

External paid AI/OCR, push providers, hosted infrastructure, paid CI, commercial
features, purchased certificates and app-store publication are excluded from agent
work. Use existing manual-review/deterministic/local fallbacks and in-app state;
show unavailable capabilities honestly. No paid trial, API-billed fallback,
credit/reset redemption, real-provider send or additional spending. Later optional
improvements must not delay independent free POC implementation.

## Archived Windows backlog (not a work queue)

Owner-approved 2026-10-29: temporary local tracking began during Jira
suspension. The standing rule was and remains: do not pay to restore access.
The last increment below merged in [PR335](https://github.com/Marachert/FinancialAssistant.Host/pull/335).
FIN-278 is parked, not completed. All subsequent priorities, status labels and
reconciliation instructions in this archive describe the previous plan only.

Current: `codex/fin-278-postgres-cluster-journal`, based on actual merged PR334.
Record durable cluster creation intent and an independently verified cluster
identity before allowing a restart to adopt its own confirmed result.
The actual least-privilege initializer, probe and installed service remain open.
Scoped Release build passed with zero warnings/errors;444/444 Windows installer
tests passed. No PostgreSQL executable was invoked.

Delivered `codex/fin-278-postgres-offline-payload`, based on actual merged PR333.
Verify and pin the approved PostgreSQL server subset from the offline bundle,
then prepare and observe an operation-owned protected NTFS publication.
Cluster initialization, service ownership and final qualification remain open.
Scoped Release build passed with zero warnings/errors and434/434 Windows
installer tests passed. Read-only candidate verification covered1583 server files.
PR334 independently reports merged=true/CLOSED: actual protected squash
`8d14af667684527c03e590fe3141723f15d9d60e` at `2026-12-09T06:47:11Z`, final
`e677b3d3d8fbda7b03ed228412615fb107331f27`. All five exact-head checks passed,
CI2161/2161 across27, zero failures/skips and final review clear.

Delivered `codex/fin-278-dependency-step-integration`, based on actual merged PR332.
The journaled Windows session owns the .NET subset and a separate receipt lease.
Both .NET and required non-.NET dependencies must be verified before later phases
may change the host. Scoped Release build0warnings/0errors and417/417 Windows
installer tests passed. Non-.NET adapters and authenticated bootstrap remain
pending; no package was run. PR333 independently reports merged=true/CLOSED:
actual protected squash `ac903e788d6f27edfecef26a4e61fe98cb696bf5` at
`2026-12-09T06:27:15Z`, final `b5a8e39b909c964a050d11a5b12904dcb7de9e02`,
five exact-head checks green, CI2144/27 without failures/skips and review clear.

Delivered `codex/fin-278-qualified-dotnet-operations`, based on actual merged PR331.
Bind the three exact runtime versions to the signed bundle. Classify protected
machine files and local x64 registry records as absent, verified or uncertain.
Connect this read-only inventory, boot evidence and the guarded launcher to the
.NET receipt coordinator. Scoped Release build0warnings/0errors and406/406
Windows installer tests passed. A read-only live probe verified all three roles
and rejected an excessive minimum. The rest of Dependencies and bootstrap are
pending; no package was run. PR332 independently reports merged=true/CLOSED:
actual protected squash `58e625dd6b8f94979874c9e6c6ef208930b8a23e` at
`2026-12-09T06:16:25Z`, final `fa142c7e62be138e6f96a13a3c8d65bcdf024fd7`,
five exact-head checks green, CI2133/27 without failures/skips, and final review clear.

Delivered `codex/fin-278-windows-boot-evidence`, based on actual merged PR330.
Read and corroborate the local kernel startup evidence needed to resume package
work after a full Windows restart. Scoped Release build and391/391 Windows
installer tests passed. Two live read-only observations confirmed a stable
identity on this Windows host. No reboot or installation was performed.
PR331 independently reports merged=true/CLOSED: actual protected squash
`fc2e4deb2cb97e8d08449248fcaaa7032f0f8749` at `2026-12-09T06:04:20Z`, final
`d8ca8b19a6cc1492a2e66893e2b352f77b7bfe27`. All five exact-head checks passed,
CI2118/2118 across27, zero failures/skips and final configured re-review clear.
The initial solution format failure was fixed by a whitespace-only commit.

Delivered `codex/fin-278-runtime-process-launcher`, based on actual merged PR329.
Add a bounded native process adapter for the exact protected installer path,
with fixed offline arguments, isolated environment and no inherited handles.
No real vendor installer is run. Authenticated composition and host probes
remain pending. Scoped Release build and384/384 Windows installer tests passed;
PR330 independently reports merged=true/CLOSED: actual protected squash
`52cb8c34f1df52158509278155b8bf05540aa873` at `2026-12-08T20:56:34Z`, final
`0892087036efcaedc87dbe592a28ea7ccf1a68d7`. All five exact-head checks passed,
CI2111/2111 across27, zero failures/skips and final review clear.

Delivered `codex/fin-278-publish-runtime-installers`, based on actual merged PR328.
Publish the three fixed runtime installer files into a protected operation
directory with readback and pinned handles. A fixture never authorizes a
machine launch; executable and actual host composition remain pending.
Scoped Release build passed with zero warnings/errors and379/379 Windows
installer tests passed. PR329 independently reports merged=true/CLOSED: actual
protected squash `20ba871cd7a77da21798b93022fbca1812cc335f` at
`2026-12-08T20:46:32Z`, final `1af532b767fdf1fa420fb62080efc035c40b6a7c`.
All five exact-head checks passed, CI2106/2106 across27, zero failures/skips
and final review clear.

Delivered `codex/fin-278-runtime-package-preparation`, based on actual merged PR327.
Record per-package intent before starting each qualified .NET prerequisite,
record actual process results, and stop safely on reboot, failure or uncertain
effects. Scoped Release build and374/374 Windows installer tests passed. The
process launcher and machine probes are still separate. PR328 independently
reports merged=true/CLOSED: actual protected squash
`90410f45a3726e4fdac04e16262c718327100069` at `2026-12-08T20:36:54Z`, final
`7ced4a5530a6fa43ee25c74d0d42f6886bffb928`. All five exact-head checks passed,
CI2101/2101 across27, zero failures/skips and final review clear.

Delivered `codex/fin-278-offline-runtime-payloads`, based on actual merged PR326.
Use the existing operation-bound staging lease to verify and hold the three
allowed .NET installer packages. The installer can copy only the exact signed
bytes for its own plan, with no package launch or machine mutation.
Scoped Release build0warnings/0errors and361/361 Windows installer tests passed.
PR327 independently reports merged=true/CLOSED: actual protected squash
`6a3cee3514066b389dd479322b2660437cbf96b8` at `2026-12-08T17:28:09Z`, final
`b056e4115ce2756154f2c17ca8c9216281419091`. All five exact-head checks passed,
CI2088/2088 across27, zero failures/skips, configured review and final channels clear.

Delivered `codex/fin-278-runtime-prerequisites`, based on actual merged PR325.
Confirm the machine .NET, ASP.NET Core and Windows Desktop runtimes match the
signed release family before taking a dependency-complete claim or applying later
journal steps. Read-only inventory is not installation, package qualification or
permission to rerun a dependency installer. Scoped restore/Release build passed
with zero warnings/errors and357/357 Windows installer tests passed. A read-only
local inventory confirmed the expected .NET8 and .NET10 files and refused .NET9.
PR326 independently reports merged=true/CLOSED: actual protected squash
`c1decf0fcda38a8af74cc92d983b1802c8e9632b` at `2026-12-08T17:18:29Z`, final
`d27495b8f26aa1e6334182542c9d6dce2b3ee668`. All five exact-head checks passed,
CI2084/2084 across27, zero failures/skips, configured review and final channels clear.

Delivered `codex/fin-278-windows-host-compatibility`, based on actual merged PR324.
Gate the journaled target on actual Windows build, installation type, native
x64 architecture and signed target membership before changing files or services.
Host lifecycle, prerequisites, resource and installed qualification are pending.
Scoped restore/build and339/339 installer tests passed on Windows with zero build
warnings/errors. Format0/1337, ledger22/22, privacy1371, Markdown161/673 passed.
PR325 independently reports merged=true/CLOSED: actual protected squash
`f423ed1db4419ddd3663f6732f45ce5971e5d2b5` at `2026-12-08T16:31:00Z`, final
`977c2773dd874f55945a1d68629686ceca1a19c6`. All five exact-head checks passed,
CI2066/2066 across27, zero failures/skips, configured review and final channels clear.

PR324 independently reports merged=true/CLOSED: actual protected squash
`2a13cc0b2c29d8220f2ad2d190c10018d9e26425` at `2026-12-08T16:18:26Z`, final
`eb31aa1bd6ec217597b06ec7c3d52d799f5502d7`. All five exact-head checks passed,
CI2043/2043 across27, zero failures/skips, review and final channels clear.

Delivered `codex/fin-278-installation-session`, based on actual merged PR323.
The protected Windows target joins the journal, file publication and disabled
registration. Read-only reconciliation checks the real filesystem and SCM
receipts before work resumes. The authenticated bootstrap and concrete remaining
lifecycle adapters are still required; no installed acceptance is claimed.
Full local restore/Release build passed, zero errors and five existing warnings.
Local2043/2043 tests across27 projects, no failures/skips, including Windows
installer316/316. Final format0/1335, ledger22/22, privacy1369 and Markdown161/669
passed. Exact-head CI/review passed as PR324.

PR323 independently reports merged=true/CLOSED: actual protected squash
`4c6ad3f0a665b147e3a63f288a096c4dd08e4a80` at `2026-12-08T13:08:54Z`, final
`4ec87dd2fd086b739ed4cdd730afe4b1a787ba6d`. All five exact-head checks passed,
CI2031/2031 across27, zero failures/skips, configured review and final channels clear.

Delivered `codex/fin-278-publish-application-files`, based on actual merged PR322.
The guarded application publisher prepares a protected operation tree, commits
the whole version without overwrite, and pins verified files through registration.
Actual Program Files/SCM operations and the authenticated installer remain pending.
Local full restore/Release build passed with zero errors and five existing
warnings. Full2031/2031 across27 passed with zero failures/skips, including Windows
installer304/304. Full format0/1334, ledger22/22, privacy1368 and Markdown161/669
passed. CI/review passed as PR323.

PR322 independently reports merged=true/CLOSED: actual protected squash
`ae710b3a11c0c980f5ea542a5b94f13cb3ac2617` at `2026-12-08T12:42:38Z`, final
`cbbf8cac8d4a45cfbd3f6ea2aa76202eb08c7647`. All five exact-head checks passed,
CI2018/2018 across27 with zero failures/skips, re-review clear. The valid ZIP
directory finding was fixed, answered and resolved only after green CI.

Delivered `codex/fin-278-application-payloads`, based on actual merged PR321.
Verify the fifteen signed, operation-staged service ZIPs, validate the Windows
application file layouts and expose hash-bound streaming reads from held files.
Protected destination publication was outside that increment.
Full local restore/Release build passed (zero errors, five existing warnings).
2015/2015 tests passed across27 projects, zero failures/skips, including288
installer tests on Windows. Format0/1333, ledger22/22, privacy1367 and Markdown
161/668 passed. Full TRX summary saved before filtered verification. After review,
the ZIP directory bounds fix passed scoped Windows291/291 and full format0/1333.
The earlier full local2015 result predates that fix; final CI/review passed as PR322.

PR321 independently reports merged=true/CLOSED: actual protected squash
`7216d3d663899de05767e6b34b5ff5fea55658db` at `2026-12-08T12:11:24Z`, final
`5d1534cec4f02b3a1d0efeb5ce193a5b2bf4646d`. All five checks passed on the exact
head, CI1969/1969 across27, zero failures/skips, configured review without
findings and all final channels clear. FIN-278 remains open.

Delivered `codex/fin-278-owned-service-registration`, based on actual merged PR320.
The internal registration step passed focused Windows verification. It creates only canonical
disabled Windows services behind a trusted session's authorization/file gate,
using protected per-service intent and confirmation receipts. No service is
changed on this PC; authenticated session integration and installed testing remain open.
Local Release build: zero warnings/errors; installer tests242/242 including20 new;
format0/1330; ledger22/22; privacy1364; Markdown161/666. Full backend CI, review
and merge passed as PR321.

PR320 independently reports merged=true/CLOSED: actual protected squash
`117b847b41d49d9b7d7c0eddbdb0aee1b292f558` at `2026-12-08T11:53:31Z`, final
`913e9defa0253218de88a2c7587094c4eddec9ee`. All five exact-head checks passed,
CI1949/1949 across27, zero failures/skips, configured review completed without
findings and all final channels clear. No FIN-278 closure or installed acceptance.

Delivered `codex/fin-278-service-preflight` was based on actual merged PR319
`edebbea98e179779ca7feddf519fb66f3949eeee`. Read-only actual Windows SCM queries
and a canonical disabled-registration preview were verified. This does
not create/change/start/stop/delete services or prove ownership from matching
configuration. All existing registrations remain conflicts pending protected
ownership integration; fresh queries remain mandatory before any future mutation.
Scoped restore/Release build passed with zero warnings/errors; final222/222
installer tests passed on Windows, including26 new cases and actual read-only
SCM/config/status queries. Restricted restore failed; approved outside-sandbox
repeat passed without disabling auditing or changing dependencies. Full format
passed with zero changes across1328 files (existing workspace-cache warnings),
Ledger22/22, privacy1362 and Markdown161/665 links passed. Full backend CI and
review/merge passed as PR320; no full local backend rerun is claimed for that PR.

PR319 independently reports merged=true/CLOSED: actual protected squash
`edebbea98e179779ca7feddf519fb66f3949eeee` at `2026-12-08T11:12:52Z`, final
`b9aac148fc045f11bb4834c9943feb86c8bd8d2e`. All five exact-head checks passed,
decoded CI1923/1923 across27, zero failures/skips, configured review completed
without findings and all final channels/labels clear. FIN-278 remains open;
no closure credit, installed acceptance or first deployment. Atlassian remains deferred.

Delivered `codex/fin-278-bundle-staging` was based on actual merged PR318
`d7cdb17ea39da42e4bd658d971ad2cf8f6bbbd7d`. Outer offline ZIP inspection and
operation-bound protected staging are implemented and merged. Final scoped
build passed with zero warnings/errors;196/196 installer tests and full1923/1923
across27 passed, zero failures/skips, finished `2026-12-08T10:59:01.2746673Z`.
Full restore/Release build passed (zero errors, five existing warnings); full TRX
summary saved before filtered runs. Privacy1360/Markdown161/663 links passed.
Final format passed with zero changes across1326 files (existing workspace-cache
warnings), Ledger22/22 passed. CI/review/merge passed as PR319. Nested payload extraction, execution
and installed acceptance remain pending.

PR318 independently reports merged=true/CLOSED: actual protected squash
`d7cdb17ea39da42e4bd658d971ad2cf8f6bbbd7d` at `2026-12-08T06:43:30Z`, final
`aa958f7bb3471bfe9c86643d00f62fe3038fc689`. All five exact-head checks passed,
decoded CI1858/1858 across27, zero failures/skips, configured review completed
without findings and final channels/labels clear. FIN-278 remains open; no closure
credit. Jira reconciliation and Confluence synchronization remain deferred.

Delivered `codex/fin-278-qualified-plan` was based on actual merged PR317
`b8d37f0752fe55a812fa6011857fa1ca65e61bcb`. Offline signed release-lock validation
and exact operation/settings binding are implemented with protected pinned-byte
verification, not archive extraction or execution. Scoped131/131 passed on Windows,
full1858/1858 across27 passed with zero failures/skips, finished
`2026-12-08T06:29:19.7285723Z`. Restore/full Release build passed (zero errors,
five existing warnings); final scoped build0warnings/0errors and tests passed
after a whitespace-only correction. Privacy1355/Markdown161/663 links passed;
final format passed with zero changes across1321 files (existing workspace-cache
warnings). CI/review/merge subsequently passed as PR318. The design inventory remains
unqualified and is never execution input. Synthetic net10.0 metadata tests do
not migrate the actual application: supported runtime delivery stays in FIN-280.

PR317 independently reports merged=true/CLOSED: actual protected squash
`b8d37f0752fe55a812fa6011857fa1ca65e61bcb` at `2026-12-08T05:47:52Z`, final
`6915e41a9dae1f72ebe290b5e9013f520f2a2eeb`. All five exact-head checks passed,
decoded CI1778/1778 across27, zero failures/skips, configured re-review clear.
The valid P2 was reproduced by six failing regressions, fixed, answered with
commit/test/green-CI evidence and resolved only after green; final channels clear.
Confluence is deferred and Jira reconciliation remains pending, not fabricated.
FIN-278 stays locally In Progress; no closure or installed acceptance credit.

The delivered initial ordered execution core and
protected durable journal are implemented; final51/51 installer tests passed on
Windows on December7. Full restore/Release build passed (zero errors, four existing
cache warnings), post-review full1778/1778 across27 passed with zero failures/skips,
finished `2026-12-07T17:49:39.1771975Z`; full TRX evidence was saved before filtered runs.
Six valid review regressions first failed, then passed after bounded abandoned-temp
cleanup. Final scoped build/format passed, zero build warnings/errors.
Privacy1350/Markdown161/661 links passed.
Format passed with zero changes across1316 files (existing workspace-cache warnings);
CI/review/merge subsequently passed as PR317.
The engine accepts only fixed step identifiers, records intent before mutation,
inspects actual owned state before retry, pauses for reboot and never activates
services. Concrete authenticated elevated Windows/package adapters, qualified
release enforcement, WPF integration and installed-host acceptance remain pending.
See the [engine contract](../engineering/windows-native-installation-engine.md).
FIN-278 is locally In Progress, not Done; no installation or closure credit.

PR316 is independently verified merged=true/CLOSED: actual protected squash
`35ab723bda91cf6e781f920cbd160baada318a6f` at `2026-11-30T20:32:10Z`, final
`a07fe4c5e7a22d91fd999701246c9c0d50b132b6`. All five exact-head checks succeeded,
decoded CI1727/1727 across26 projects, zero failures/skips, configured review
completed without findings and all final review channels clear. Confluence is
explicitly deferred; no Jira transition is claimed. FIN-209 remains open.

The delivered `codex/fin-209-restore-preparation` increment was based on PR315
`8368c5054725819293a52c4b797b7fd1da8eabf1`. The preparation coordinator validates
the trusted package binding and all30 artifacts before target acquisition,
stages/resumes only an exact owned inactive journal, and requires all13 owner
checks plus configuration/object/retention and zero-provider-send proofs. It does
not activate services. Fresh November30 restore/Release build passed (zero errors,
five existing warnings); full1727/1727 across26 projects, including Recovery264/264,
passed with zero failures/skips, finished `2026-11-30T20:24:51.0098534Z`. Full TRX
evidence was saved before filtered tests. Format passed with zero changes across
1305 files (existing workspace-cache warnings); guarded delivery completed as PR316.
Privacy1343 and Markdown160/658 links passed; the official skill validator passed.
The same branch
includes owner-requested delivery-skill/policy alignment, not unrelated plugin
rewrites. No FIN-209 closure or deployment credit is claimed.

PR315 is independently verified merged=true/CLOSED: protected squash
`8368c5054725819293a52c4b797b7fd1da8eabf1` at `2026-11-22T22:01:20Z`, final
`57c13c715b9dc9f09fd19ad41b4483295ef3a155`. All five exact-head checks succeeded,
decoded CI1623/1623 across26 projects with no failures/skips, configured review
clear and all twelve post-merge Confluence full bodies verified. Evidence below
predates that merge and remains historical, not the current branch state.

Release-first next step: complete FIN-278's actual installation execution path, FIN-279's WPF wizard
and FIN-280's runnable bundle. FIN-207/208/209 integration and approved-host
qualification stay explicitly pending; do not turn them into false Done states
or add unrelated backup refinements. No service installation on the owner's PC.

### Deferred Confluence Reconciliation

Last fully synchronized delivery is PR315 (Delivery210/Bootstrap598,
Architecture175/Security50/Testing68/Deployment138/Release138/Home150/Overview140,
AI39/TestPlan22/Safety26). After release/deployment reconcile the restore
preparation contract, release-first policy/skill changes and subsequent actual
installer deliveries against their final GitHub PR/head/merge/test evidence.
No new Confluence update or remote Jira transition is claimed during deferral.

### Historical Verification

Latest local verification: full1623/1623 across26, zero failures/skips, finished
`2026-11-21T13:50:46.6575995Z`; restore/Release build passed (zero errors, four
existing cache warnings). All eight recovery scopes and normal Receipt/AI passed
with cleanup. Format zero changes/1303 files, ledger21/21, privacy1341 and
Markdown160/656 links passed. November21 evidence was re-read on November22,
not rerun. CI/review/protected delivery remain pending; no FIN-209 closure.

Current FIN-209 increment: `codex/fin-209-receipt-ai-restore`, from actual main
`95471121cd6cc720f56dee6a7979ededd9cb7320`. PR314 is independently verified merged
at `2026-11-21T13:00:38Z`, final `4ab22d2b5b0229e944562310dcbff81138808e52`, all
five checks green and configured review clear, CI1622/1622 across26, no failures/
skips. All nine post-merge Confluence bodies were verified: Delivery206,
Bootstrap594, Architecture173, Security48, Testing66, Deployment136, Release136,
Home148, Overview138. The Receipt/AI follow-on adds a separate five-artifact
restore scope: two schemas, two portable key bundles and encrypted receipt
objects restored into a new empty protected directory. Actual scoped recovery
passed at `2026-11-21T13:21:55.0563799Z`, including crash/restart, wrong-key denial,
unchanged SQL records and object ciphertext, receipt deletion/retention and zero
synthetic provider calls during replay. Full local baseline passed as recorded
above; protected delivery remains pending. FIN-209 stays open without closure
credit or first-user readiness.

| Key | Local state | Scope and dependencies |
| --- | --- | --- |
| FIN-288 | Verified Merged; Jira reconciliation pending | PR291 actual `c4e6a9e15ab2602aa1d68fc45b48bf4899634e60`, merged `2026-10-29T10:11:34Z`; final `5b9a5c04571011cbb86b2fc9b4145d7e9a89d09a`, all five CI green, completed review no findings, post-merge Confluence verified. Closure PR292 also verified merged as `c46b2ed5d313469d83e8b6c2e4da2c968318f94f` before FIN-289 began. |
| FIN-289 | Verified Merged; Jira reconciliation pending | [PR293](https://github.com/Marachert/FinancialAssistant.Host/pull/293) actual `f870733b35bc1d74a4248f882d4426faeef1e92e`, merged `2026-10-29T13:53:43Z`; final `77adda433b0e8f3d58c6495a50bc34617615326d`, all five CI green, both valid findings fixed/tested/evidenced/resolved after green, re-review no findings and nine post-merge Confluence bodies verified. Native minimized Audit metadata/replay/retention, not live transport or installed acceptance. |
| FIN-276 | Verified Merged; Jira reconciliation pending | [PR295](https://github.com/Marachert/FinancialAssistant.Host/pull/295) actual `d142b075dced5847da8f12f9d237763e50d06e2c` at `2026-11-02T00:29:46Z`, final `2a78ae2c35c6a83218892073a65fff8226a770e8`, all five exact-head checks green, configured re-review clear and sixteen post-merge Confluence full bodies verified. Native financial event delivery and actual crash/replay, not installed or first-user acceptance. |
| FIN-286 | Verified Merged; Jira reconciliation pending | [PR297](https://github.com/Marachert/FinancialAssistant.Host/pull/297) actual `d1704ab108892d8ee7007633066d5d9a21d751d5` at `2026-11-02T04:57:18Z`, final `bf9326a7b2eba1c403c3a7c2af2f2cebb1ed5f7c`, all five exact-head checks green and configured review clear. Full1286/1286, [all nine actual owned database scenarios and separate native-file recovery](../engineering/native-persistence-qualification.md) passed; nineteen post-merge Confluence full bodies verified. Not installed or first-user acceptance. |
| FIN-207 | In Progress; implementation merged, qualification pending | [PR299](https://github.com/Marachert/FinancialAssistant.Host/pull/299) independently verified merged=true/CLOSED: actual protected squash `f3e117ce127d4f204bb2a88d568badaf6ad3e358` at `2026-11-02T14:30:58Z`, final `d057950852f78b163bef5ca913384c38fa1431d0`; all five exact-head checks passed (Backend41460084729/Mobile41460084524/Admin41460084647), re-review completed `2026-11-02T14:18:08.465944Z` with no findings. One valid finding was reproduced, fixed, regressed, answered with commit/test/CI evidence and resolved only after green; final channels/labels/scope/mergeability were clear. [Direct Kestrel HTTPS contract](../engineering/windows-native-https.md), full1344/1344 across25 projects, zero failures/skips, Gateway80/80, Hosting102/102; full baseline build0errors/5pre-existing warnings, review-fix scoped build0warnings/0errors, format/privacy1303/Markdown158/574/manifest passed. Ten affected Confluence full bodies verified; the actual-merge snapshot was verified at Delivery157/Bootstrap546. FIN-278 integration and approved-host acceptance remain required: FIN-207 is NOT Done and adds no closure credit. No public exposure, certificate purchase, machine installation or additional spending. |
| FIN-208 | In Progress; runtime component merged, integration/qualification pending | [PR301](https://github.com/Marachert/FinancialAssistant.Host/pull/301) independently verified merged=true/CLOSED: actual protected squash `63fe6b12e8ba2e9cd6f7e24a16b52c91cf74cfb6` at `2026-11-02T20:45:37Z`, final `b2072ab474616f6eb854619555d66da28814e7ea`. All five exact-head checks passed (Backend41519403037/Mobile41519402763/Admin41519402719); configured re-review completed `2026-11-02T20:30:12.075428Z` with no findings. The valid missing-baseline P1 was reproduced by six regressions, fixed, evidenced in reply4447399430 and resolved only after green. [Typed protected configuration, Windows DPAPI packages, service-bound read-only artifact loading, mandatory SCM configuration and conservative rotation preflight](../engineering/windows-native-protected-configuration.md); final full1451/1451 across25 projects, zero failures/skips, Hosting209/209, Gateway80/80. Nine final pre-merge Confluence full bodies verified; central actual-merge snapshots verified at Delivery164/Bootstrap552. Privileged atomic activation, first-admin bootstrap, coordinated credential rotation, FIN-278/279 integration, FIN-209 portable recovery and approved-host qualification remain mandatory. Machine-bound protection alone is not a backup. No paid provider, machine installation or closure credit. |
| FIN-209 | In Progress; portable component merged, complete recovery/integration pending | [PR303](https://github.com/Marachert/FinancialAssistant.Host/pull/303) independently verified merged=true/CLOSED: actual protected squash `379e6fc630b62aa0f1f269188db89c3e45ac66bd` at `2026-11-03T08:21:44Z`, final `4515a8229b89a43a0e94866d2972369b84df8237`. All five exact-head checks passed (Backend41600143931/Mobile41600143848/Admin41600143814); configured review completed `2026-11-03T08:03:10.597513Z` without findings, all final channels/labels clear. [Portable authenticated artifacts/key wrapping and actual owned Income/Expense restore drill](../engineering/windows-native-recovery.md); full1484/1484 across26 projects, zero failures/skips, real wrong-key denial and crash/restart business reconciliation with verified cleanup. Nine pre-merge Confluence full bodies verified. All-owner consistency, receipt/configuration capture, authenticated complete manifests, broker/search recovery, retention/scheduling, update/repair preservation, FIN-278/280 integration and approved-host qualification remain mandatory. Same-cluster synthetic two-owner proof is not complete POC backup; no Done or completion credit. No production/shared restore, installation or additional spending. |
| FIN-278 | In Progress locally | Ordered execution core and protected journal underway; authenticated privileged adapters, package enforcement and integration remain pending. No SCM installation on this working PC. |
| FIN-279 | Pending | WPF installation/maintenance wizard. |
| FIN-280 | Pending | Qualified versioned packaging, repair/update/safe uninstall, integrity/notices/support checks. Do not replace package trust checks with paid purchases or silent bypasses. |
| FIN-281/206 | Pending owner-run qualification | Reproducible Windows lifecycle harness and actual installed-host acceptance. Mark unavailable environments/tests pending, not passed. |

FIN-270 remains open locally with15/19 verified complete; last verified Jira snapshot had11/19 Done.
FIN-271/272/273/274/282/283/275/284/277/285/287 were verified Done. A parent cannot
close merely because child code exists; its integrated acceptance still applies.

FIN-276 is verified merged through PR295. Its reviewed scope includes durable
native broker/outbox/inbox delivery through Analytics, Score, Recommendation
preparation and minimized Audit, with authorized Profile input and private order.
Full1282/1282 tests and actual message-specific replay/restart passed; all owned
fixture processes stopped. See the [lifecycle guide](../engineering/native-lifecycle-delivery.md).
FIN-286 now verifies the migration/retention/recovery crosswalk across all nine
database scenarios and thirteen business owners. FIN-207 implementation PR299 and
its checkpoint PR300 are actually merged; FIN-207 qualification stays open. The
FIN-208 runtime component is also actually merged; its integration/qualification
stays open. The next independent prerequisite is FIN-209 before installer work.
FIN-209 now has a [bounded portable recovery component and actual two-owner
restore drill](../engineering/windows-native-recovery.md): local full1484/1484,
wrong-key denial, exact financial reconciliation/replay and real crash/restart
passed. This is not whole-POC backup or FIN-209 closure; integrated coverage and
qualification remain open, without additional completion credit.
The manifest component is actually merged through [PR305](https://github.com/Marachert/FinancialAssistant.Host/pull/305):
protected squash `edc4a76155d68ebed032bbca06845de7b810c000` at
`2026-11-03T08:57:26Z`, final `5dc07721b8dcef2bccd8a7228ed0810e414481d7`, all five
exact-head checks green (Backend41606135388/Mobile41606135402/Admin41606135375),
configured review completed `2026-11-03T08:50:30.176799Z` without findings and
final channels clear. It supplies bounded authenticated
inventory validation for 13 databases, 16 configurations including Summary and one
receipt-object bundle. Metadata coverage is not actual quiescence/capture or
whole-application restore. No Done or extra completion credit.
Local follow-on full1528/1528 across26 projects, recovery75/75, zero failures/skips;
this is manifest metadata/artifact validation, not another actual business drill.
The package component is actually merged through [PR306](https://github.com/Marachert/FinancialAssistant.Host/pull/306),
actual `ce26f8344982b884e2f5ba0cb4c01fc1b6fd5ce6` at `2026-11-03T09:35:20Z`, final
`ab4297866f02158bd4ee8d1573e68bdab7e74723`, all five exact-head checks green
(Backend41610686585/Mobile41610686653/Admin41610686645), configured review clear
at `2026-11-03T09:25:17.152848Z` and final channels clear. It supplies encrypted package construction,
caller-owned stream writing and independent all-artifact authentication, including
owned file/failure tests. Actual quiescence/capture, destination provisioning,
atomic publication, scheduling and installer/business acceptance remain open.
The protected destination component is actually merged through
[PR307](https://github.com/Marachert/FinancialAssistant.Host/pull/307), actual
`938ba7d3af08a015ab22178e497fe9da79cfec61` at `2026-11-04T10:10:10Z`, final
`02f0a83d0bfb63a76c0b2f55bb872dfe2a29b951`. All five exact-head checks passed
(Backend41810861267/Mobile41810861173/Admin41810861214), configured review clear
at `2026-11-04T09:58:20.226277Z`. The valid abandoned-temporary-file finding was
fixed, regressed, answered with commit/test/CI evidence and resolved after green.
Final channels/labels were clear; five affected Confluence bodies and central
post-merge Delivery182/Bootstrap570 were verified. Full local baseline1557/1557
and fresh review-fix scoped105/105 are separate results, not a new combined count.
The original12MiB helper default/constructor remain unchanged; this consumer
explicitly opts into128MiB. Private existing NTFS roots, atomic no-overwrite saves,
identical retries, persisted-byte checks and authenticated opens preserve existing
archives; startup removes only validated abandoned temporary files under the lease.
The coordinator is actually merged through
[PR308](https://github.com/Marachert/FinancialAssistant.Host/pull/308), actual
`e469e2b1bd7c27046078a4656af0802cfd850ead` at `2026-11-04T20:39:29Z`, final
`5b1ac33fa8189f7f5f05b6d2ae6dabac70ff01d9`, all five checks green
(Backend41816672625/Mobile41816672779/Admin41816672565), configured review clear
at `2026-11-04T10:51:01.849646Z`, final channels/labels clear and actual-merge
Confluence Delivery185/Bootstrap573 verified. Final decoded CI1614/1614 across26
projects is distinct from local baseline1613 and final scoped Recovery161/Gateway80.
The initial CI failure remains failed; a minimal test-only TLS fixture repair
passed fresh fixing-head CI without changing production limits. This is
ordered orchestration with a trusted privileged adapter contract, not implemented
SCM/broker/SQL capture actions or actual all-owner business restore. Root provisioning,
actual capture, scheduling and integrated/installed acceptance remain open;
no Done or completion credit.
That FIN-209 increment used `codex/fin-209-profile-category-restore` from the
then-current main. A separately selected Profile/Category owned restore drill passed
initial and actual immediate-crash/restart phases with cleanup verified at
`2026-11-04T21:02:14.3977960Z`. It proves recovered key access/wrong-key denial,
new-empty-target restore, exact preferences/category/outbox/deletion snapshots
and independent role denial, identical recovered-event replay and conflicting
replay rejection without changing pending-event/business hashes. This is not one atomic four-owner boundary with the
Income/Expense drill, complete13-owner recovery, installed acceptance or a closure.
The Profile/Category increment is actually merged through
[PR309](https://github.com/Marachert/FinancialAssistant.Host/pull/309), actual
`53c0a3f41ce20c871a1a8231a596ac3c00eff9f4` at `2026-11-04T21:28:32Z`, final
`4f08be7332c4050c59e35f68d1440e19512e1540`; all five checks green
(Backend41914728090/Mobile41914728014/Admin41914728194), decoded CI1617/1617 across26,
review clear at `2026-11-04T21:18:59.878229Z`, final channels/labels clear and
post-merge Confluence Delivery188/Bootstrap576 verified. No closure credit.
That Identity increment used `codex/fin-209-identity-restore` from the then-current main.
The Identity-only owned recovery scope passed initial and actual immediate-crash/
restart phases with cleanup at `2026-11-04T21:42:54.5522512Z`. It captures compatible
synthetic source configuration/data keys, checks account/session/challenge/outbox
state and duplicate/conflicting replay denial, and validates a real native sign-in
and JWT inside an explicitly rolled-back transaction. Google/Apple/phone remain
disabled and events pending transport. This is not real DPAPI export, replacement-
host provisioning, one atomic five-owner boundary, complete backup or installed
acceptance. Remaining all-owner consistency/integration gates stay open.
Local full1618/1618 across26 projects, zero failures/skips, passed through
`2026-11-04T22:04:26.4849056Z`; normal Identity and both earlier recovery scopes
also passed with cleanup. This is not a new closure or exact-head CI claim.
The Identity increment is actually merged through
[PR310](https://github.com/Marachert/FinancialAssistant.Host/pull/310), actual
`4f60aef945c09278fcdb86f63ce99583aea6687d` at `2026-11-04T22:50:26Z`, final
`2d01458b2243b958f44d4a86b40b3a1670296cb6`, all five exact-head checks green
(Backend41922585385/Mobile41922585390/Admin41922585560), decoded CI1618/1618 across26,
review clear at `2026-11-04T22:09:51.055926Z`, final channels/labels clear and
post-merge Confluence Delivery191/Bootstrap579 verified. No closure credit.
That Intake increment used `codex/fin-209-intake-restore` from the then-current main.
The explicit Intake scope captures its three owned synthetic schemas and key sets
together: Transaction Intake, Income and Expense. Exact drafts/confirmations,
financial and bounded complete outbox-row hashes, owner/currency/role isolation,
replay/conflict denial and expired-source absence are required before and after
actual crash/restart. This is not complete13-owner backup or installed acceptance;
the actual three-owner restore/crash/restart drill passed with cleanup at
`2026-11-04T22:58:28.8772565Z`. Normal Intake and all three previous recovery scopes
passed with cleanup. Local full1619/1619 across26 projects, zero failures/skips,
finished `2026-11-04T23:17:39.3461300Z`; restore/Release build, full format and final
Ledger21 passed. Those local results were not themselves CI/review/merge acceptance.
The Intake increment is actually merged through
[PR311](https://github.com/Marachert/FinancialAssistant.Host/pull/311), actual
`b0045e0a24ddfdb7a23cdf382654ca102185c4c6` at `2026-11-04T23:33:56Z`, final
`177b3c6c45dd5e7a99d9d504fa6d5346b756ef26`. All five exact-head checks passed
(Backend41933146568/Mobile41933146592/Admin41933146549), decoded CI1619/1619 across26,
configured review clear `2026-11-04T23:23:33.864792Z`, final channels/labels clear,
post-merge Confluence Delivery194/Bootstrap582 verified. No closure credit.
That Audit increment used `codex/fin-209-audit-restore` from the then-current main.
Audit recovery must preserve all bounded entry/replay-receipt hashes, original
timestamps and minimum retention, revoked-admission historical reads, physical
expired-payload absence and immutable replay. Its empty Score schema exists only
for independent role-isolation/readiness checks, not Score business recovery.
The actual Audit restore/crash/restart passed with cleanup at
`2026-11-04T23:44:31.0064620Z`. Normal Audit and all four earlier recovery scopes
also passed with cleanup after the scope-table refactor. Local full1620/1620 across26
projects, zero failures/skips, finished `2026-11-05T00:05:17.2758050Z`; full restore/
Release build, format0/1299 and Ledger21 passed. These were local results only.
The Audit increment is actually merged through
[PR312](https://github.com/Marachert/FinancialAssistant.Host/pull/312), actual
`f6a00e883ecda69f4716b532a398dd8374a578d8` at `2026-11-05T00:22:41Z`, final
`67428cab193fd86c0bd77c46a1e8b54cc4fcc550`, all five checks green
(Backend41939225637/Mobile41939225893/Admin41939225658), decoded CI1620/1620 across26,
review clear `2026-11-05T00:10:55.447674Z`, final channels/labels clear and
post-merge Confluence Delivery197/Bootstrap585 verified. No closure credit.
FIN-209 now continues on `codex/fin-209-projection-restore` from that actual main.
The separate Summary/Analytics restore/crash/restart passed with cleanup at
`2026-11-05T00:53:07.5112343Z`: all stored records match their source digests before/
after replay, both rebuilds retain100 staged records, pending publications remain
unacknowledged and exact totals/owner/role/key isolation pass. The native bounded
read-only inspector reuses the production outbox decoder without cursor writes.
Earlier failed fixture/extraction attempts remain failed. Normal Projections and
all five earlier recovery scopes passed with cleanup. Local full1621/1621 across26
projects, zero failures/skips, passed through `2026-11-05T01:25:32.4367174Z`;
restore/Release build passed with zero errors/five existing warnings. Exact-head
CI/review/protected merge remain required. No complete POC backup is claimed.
The Projections increment is actually merged through
[PR313](https://github.com/Marachert/FinancialAssistant.Host/pull/313), actual
`53cbc2ed55136858affcf9deceb4ebf06f429d74` at `2026-11-21T11:17:38Z`, final
`1f4401d5444e7532d06733019032d18788873291`. All five exact-head checks passed
(Backend41961264489/Mobile41961264522/Admin41961264611), decoded CI1621/1621
across26 projects and configured review completed `2026-11-05T03:24:33.759845Z`
without findings. Final fresh channels/labels were clear; actual-merge Confluence
Delivery202/Bootstrap590 were verified. Original November5 tests are not newly
executed November21 tests. Jira now returns404; local tracking remains active
without inventing the cause or a transition. No completion credit is added.
FIN-209 continues on `codex/fin-209-insights-restore` from that actual main.
The separate Score/Recommendations/Notifications recovery scope passed actual
owned new-target restore/crash/restart and cleanup at
`2026-11-21T12:18:22.2926074Z`, including recovered keys/wrong-key denial, complete
stored-record digests, immutable replay and preserved pending work. Compilation
passed with zero errors/two MSBuild cache-file warnings. Normal Insights passed
with crash/restart and cleanup at `2026-11-21T12:19:31.2270895Z`; all six earlier
scope regressions passed with cleanup and both phase proofs. Local full1622/1622
across26 projects, zero failures/skips, passed through
`2026-11-21T12:39:04.5095894Z`; restore/build0errors/5warnings and fullformat0/1301
passed. Exact-head CI/review, protected merge and post-merge evidence remain
required. Complete POC backup,
installed acceptance or closure is not inferred from this separate scoped drill.

No pending installed qualification is silently waived to advance. Native first-user
bootstrap, Profile-only refresh and protected machine deployment remain explicit
launch gaps, not inferred acceptance.

## Progress And Evidence

Current local verified completion is **197/215, 91.6%**, P9 **21/39, 53.8%**;
first-user **Not Ready**. Increase from FIN-286 is100/215=0.4651percentagepoints,
reported+0.5pp before rounding. This is **not a new live Jira census**. See
[structured actual-merge evidence](LOCAL_DELIVERY_EVIDENCE.json) and
[the progress snapshot/history](POC_PROGRESS.md). No scope denominator or duplicate
rule changed; FIN-288, FIN-289, FIN-276 and FIN-286 each receive one unique local completion credit.
This maintenance adds none.

Last verified published census: **193/215, 89.8%**, P9 **17/39, 43.6%**;
first-user **Not Ready** at that historical snapshot. Subsequent FIN-288/289 local
credits are recorded separately above; this tracking document adds no feature credit.
See [the progress history](POC_PROGRESS.md).
This is not a new live Jira census.

FIN-289 local closure2026-10-29: actual PR293 merge/final head are recorded above.
All five final-head checks passed (Backend40883169464, Mobile40883169618,
Admin40883169414); re-review completed13:36:39.395023UTC with no findings. Timeout
and historical-admission findings were fixed, tested, replied4413120306/4413122660
and resolved only after green. Full1128/1128 baseline and final30/30 scoped Audit
regressions passed, not an inferred second full suite. Actual isolated PostgreSQL
initial/immediate-crash/restart cleanup verified13:30:10UTC, including revoked
producer/removed-class historical reads and31 physical expiry deletions; installed
false/releaseReadyfalse. Final changed-source format, privacy1228 and Markdown155/514
passed. Nine post-merge Confluence full-body readbacks verified. This guarded ledger
publishes195/215 without fabricating Jira Done or first-user acceptance.

Closure PR294 was independently verified merged=true/CLOSED as
`bd1560d40befa91f14d9469032c26c43dbe70e3d` at `2026-10-29T15:14:41Z`, final
`25f3fe290ca6ba7683193f077299126b9920afe2`, all five checks green
(Backend40897270706, Mobile40897270848, Admin40897271035), review no findings and
clear final channels. Nine final Confluence current bodies and eight additional
mapped architecture/storage/index/workflow pages were fully read-back verified.
FIN-276 started only after that publication and fresh main/duplicate/scope recovery.

FIN-288 local verification increment 2026-10-29: the expanded combined owned
PostgreSQL Score and Recommendations/Notifications fixture passed initial and
immediate-crash/restart phases; cleanup verified `2026-10-29T09:17:06Z`,
installed=false/releaseReady=false. Separate roles, rollback, concurrent replay,
lifecycle/preferences, Score input, trigger deduplication and immutable outbox
acknowledgements were exercised. Unit results: Score 29/29 and Recommendations/
Notifications 41/41. Full restore and Release build passed (zero errors, five
existing warnings); all 1119 tests across 24 projects passed, none skipped.
Markdown 154 files/500 links and the unqualified native manifest passed.
Full formatting verified zero changes across 1170 files; staged privacy 1216 passed.
Confluence Delivery, Bootstrap, Home, Overview, Architecture, Catalog, Release
and Testing pages were updated with complete-body readback verification.
All five exact-head checks passed (Backend40853974694, Mobile40853974669,
Admin40853974692); configured review completed10:01:35UTC with no findings,
final channels clear. Protected expected-head squash and independent post-merge
read verified actualc4e6a9e15ab2602aa1d68fc45b48bf4899634e60 at10:11:34UTC.
Eight post-merge Confluence full-body readbacks passed. Local FIN-288 closure and
its guarded ledger PR292 are verified. Actual closure merge
`c46b2ed5d313469d83e8b6c2e4da2c968318f94f` at `2026-10-29T10:51:04Z`, final
`7cc75cb204158b31d447bdfca0b18e80469e3ca7` all five CI green, completed review no
findings; all eight final Confluence closure-ledger readbacks verified. FIN-289
started only after this publication and fresh state recovery.

FIN-287 implementation PR289 actually merged
`e6b8f6abc8dac24911eafda65f6515a7feed384a` at `2026-10-20T21:12:28Z`.
Closure ledger PR290 actually merged `93ff1ef01988789e49b78068afcd0b0cd6a15553`
at `2026-10-21T04:34:40Z`. Final ledger head
`aa49e380a88c119b1d69efd79669e0548d87c839` had all five checks green, both valid
findings fixed/evidenced/resolved after green and completed re-review with no
further findings. All 27 affected Confluence post-merge readbacks were verified.

## Pending Jira Reconciliation

- FIN-288: verify live scope/ownership and reconcile the actual PR291 evidence;
  it was last verified In Progress. No Jira Done transition is claimed.
- FIN-289: verify live scope/ownership and reconcile actual PR293 and its reviewed
  tests/CI/Confluence evidence. No Jira transition is claimed during suspension.
- FIN-276: reconcile actual PR295 scope/merge/verification evidence when Jira returns.
- FIN-288, FIN-289 and FIN-276 are locally verified complete during the outage. Preserve
  the separate stale Jira baseline and do not double-count it after reconciliation.
- Preserve prior actual merge/closure history and canonical duplicate rules.
