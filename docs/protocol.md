# Protocol (internal, not stable until Phase 4)

## C# → page

Each command is one script: `arbor.apply(<command>)`.

| `op` | Other fields |
| --- | --- |
| `text`, `html` | `selector`, `value` |
| `addClass`, `removeClass`, `toggleClass` | `selector`, `name` |
| `setAttr` | `selector`, `name`, `value` (string) |
| `toggleAttr` (used by `Hidden`, `Enabled`) | `selector`, `name`, `value` (bool) |
| `listen`, `unlisten` | `selector`, `event` |

```json
{"op":"text","selector":"#status","value":"Connected"}
```

Reads use `EvaluateScriptAsync` with `arbor.getAttribute(selector, name)`.

## Page → C#

```json
{"type":"ready"}
{"type":"error","message":"text: No element matches '#missing'"}
{"type":"event","event":"click","selector":".square","id":"e2","value":null,"checked":null,
 "key":null,"data":{"square":"52"},"ctrlKey":false,"shiftKey":false,"altKey":false,"metaKey":false}
```

On `ready`, `Dom` sends `listen` for every registration, then held commands, then raises `Ready`.

## Photino framing

Photino carries only strings, so `PhotinoHost` adds a layer that Arbor.Core never sees:

| Direction | Frame |
| --- | --- |
| C# → page | `{"id":0,"script":"..."}` (`id` > 0 asks for a result) |
| page → C#, application message | `m` + JSON |
| page → C#, evaluation result | `r{"id":1,"result":...}` or `r{"id":1,"error":"..."}` |

## Errors

Commands are fire-and-forget. A selector that matches nothing, or a handler that throws, raises
`Dom.Error` (stderr if unhandled). Dispatch continues.
