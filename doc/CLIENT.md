# Manage clients

![clients](assets/clients.png)

## Client details

![client-details](assets/client-details.png)

## Token exchange

To let a client use the [RFC 8693](https://datatracker.ietf.org/doc/html/rfc8693) token exchange grant:

1. Add the `urn:ietf:params:oauth:grant-type:token-exchange` grant type to the client.
2. If the client must exchange tokens issued to **other** clients, add a client property named `token_exchange_allowed_subject_clients` whose value is a space-separated list of client ids, for example `client-a client-x`. A client can always exchange its own tokens. By default, exchanging the tokens of any other client is denied.

The request must contain `subject_token`, `subject_token_type=urn:ietf:params:oauth:token-type:access_token` and `exchange_style`:

| `exchange_style` | Result |
|---|---|
| `impersonation` | The new token represents the subject. |
| `delegation` | Same as above, plus an `act` claim holding the `client_id` of the calling client. |
| `custom` | Same as `impersonation`; reserved for custom extensions. |

Notes:

- The issued token's `client_id` is always the client that authenticated the request, never the client of the subject token.
- Requested scopes must be a subset of the subject token's scopes; otherwise the request fails with `invalid_scope`.
- The `resource` and `audience` parameters are not supported and are rejected with `invalid_target`.