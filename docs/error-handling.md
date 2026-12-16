# Error handling

## Rule

A failure goes to whoever is waiting for it.

- **Commands** return nothing, so failures arrive later at `Dom.Error` as a `DomError`.
- **Reads** are awaited, so they throw.

```csharp
ui.Error += error => log.Write(error.ToString());
// NoMatch [text '#missing']: No element matches '#missing'
```

Without a subscriber, errors go to stderr.

## Codes

| `DomErrorCode` | Meaning | `Op` |
| --- | --- | --- |
| `NoMatch` | selector matched nothing | command, or `getAttribute` |
| `InvalidSelector` | selector is not valid CSS; a `listen` is refused | command, or `getAttribute` |
| `CommandFailed` | the page refused for another reason (for example an illegal class name) | command, if from one |
| `HandlerFailed` | `Ready` or an event handler threw; `Exception` is set | `ready` or event type |
| `Protocol` | unreadable message or version mismatch | none |
| `Host` | the host could not run a command's script | command |

## Reads

| Situation | Exception |
| --- | --- |
| before `Ready` | `InvalidOperationException` |
| no match, invalid selector | `DomException` (`Error.Code` says which) |
| window closed | `TaskCanceledException` |

## Isolation

Nothing stops dispatch: a throwing handler does not stop the other handlers for that event, and
a throwing `Error` subscriber is logged to stderr.

## Limitation

A command error names the `op` and selector but has no C# stack trace, because the failure is
reported after the call returned. Capturing a stack for every command was not worth the cost.
Search for the selector, or set a breakpoint in the `Error` handler and in the setter.
