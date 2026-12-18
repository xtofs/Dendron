# Dendron protocol, version 5

The messages between the library and `dendron.js`. It is internal: applications use the C# API.
The C# types are in `src/Dendron/Core/Protocol.cs`.

## Transport requirements

A host must provide:

- scripts executed in the order they were sent, callable from any thread;
- `EvaluateScriptAsync` returning the script's result as JSON;
- `window.dendronHost.post(string)`, defined before the runtime runs, delivering strings in order.

## Version

`Protocol.Version` in C# and `PROTOCOL` in `dendron.js` are both `5`.
Version 2 added the `value` command, and `clientX` and `clientY` on events. Version 3 let
`dendron.apply` take an array. Version 4 only renamed the project from Arbor: `arbor.apply`,
`arbor.getAttribute`, `window.arborHost` and the `arbor` message handler became the `dendron` ones. Version 5 added `appendHtml` and `prependHtml`.
The page sends its number in
`ready`. On a mismatch the library reports a `Protocol` error and sends nothing.

Bump both for any change the other side would get wrong, including a new `op` or message type.
Receivers ignore unknown fields, so adding an optional field needs no bump.

## C# → page

A script is `dendron.apply(<command>)`, or `dendron.apply([<command>, ...])` for a batch. An array
is applied in order in one task, so no frame is drawn part way; each command fails on its own.

| `op` | Fields besides `selector` | Effect on the first match |
| --- | --- | --- |
| `text` | `value` | `textContent = value` |
| `html` | `value` | `innerHTML = value` |
| `appendHtml`, `prependHtml` | `value` | `insertAdjacentHTML` at `beforeend` or `afterbegin` |
| `value` | `value` | the `value` property, what a form control shows |
| `addClass`, `removeClass`, `toggleClass` | `name` | `classList` |
| `setAttr` | `name`, `value` (string) | `setAttribute` |
| `toggleAttr` | `name`, `value` (bool) | adds or removes the attribute |
| `listen`, `unlisten` | `event` | starts or stops forwarding; matches any element |

```json
{"op":"text","value":"Connected","selector":"#status"}
```

Field order in commands is not significant.

A read is an evaluation, `dendron.getAttribute(selector, name)`, returning one of:

```json
{"value":"Your name"}
{"error":{"code":"noMatch","message":"No element matches '#x'"}}
```

`value` is `null` if the element lacks the attribute. Reads never throw in the page, so hosts
need not agree on how script exceptions surface.

## Page → C#

`type` must be the first property.

```json
{"type":"ready","version":4}
{"type":"error","code":"noMatch","message":"No element matches '#x'","op":"text","selector":"#x"}
{"type":"event","event":{"type":"click","selector":".square","id":"e2","value":null,
 "checked":null,"key":null,"clientX":212,"clientY":540,"data":{"square":"52"},
 "ctrlKey":false,"shiftKey":false,"altKey":false,"metaKey":false}}
```

- `value` is set only when the event target's `value` is a string; `checked` only when boolean.
- `clientX` and `clientY` are numbers for mouse and pointer events and `null` otherwise.
- `op` and `selector` are absent from an error that did not come from a command.
- Error codes sent by the page: `noMatch`, `invalidSelector`, `commandFailed`.

## Ordering and lifecycle

- Commands run in the order sent. A read sees the commands sent before it.
- Before `ready`, the library holds commands. Reads throw instead.
- On `ready` it sends every `listen`, then the held commands, then raises `Ready`.
- A second `ready` (page reload) registers listeners again and raises `Ready` again. Commands
  sent while the page is reloading are lost.
- After the window closes, commands are dropped and pending reads are cancelled.

## Serialization

- `System.Text.Json`, web defaults (camelCase). Records with a type discriminator
  (`op` outbound, `type` inbound); enum values as camelCase strings.
- The default encoder escapes `<`, `>`, `&`, U+2028 and U+2029, so JSON can be placed directly
  inside a script.
- Reflection-based. Trimmed or AOT publishing is untested; moving to a source-generated
  `JsonSerializerContext` would be the fix and does not change the wire format.

## Host framing (both native hosts, not part of the protocol)

| Direction | Frame |
| --- | --- |
| C# → page | `{"id":0,"script":"..."}` (`id` > 0 asks for a result) |
| page → C#, application message | `m` + JSON |
| page → C#, evaluation result | `r{"id":1,"result":...}` or `r{"id":1,"error":"..."}` |

## Batching

Only on request, with `ui.Batch()`: see [batching.md](batching.md).
