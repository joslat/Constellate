# Open serves a web page (W13b)

6 December 2026. A page the agents built ("What can I cook?") loads its own ES modules and Relate's WebAssembly build. A
browser refuses module scripts from a file, so "Open" with the system's default program showed a page that did not work.

## What Open does now

For a recorded file whose path ends in `.html` or `.htm`, after the same digest check as before:

- The window serves its workspace checkout over HTTP on `127.0.0.1` only, on a port the system chooses
  (`WorkspacePageServer`, plain .NET sockets, no URL reservation, no new package), and opens the browser at
  `http://127.0.0.1:<port>/<recorded path>` through the same launcher Open always used (`OpenWithShell`).
- One server per window: started by the first Open of a page, reused, stopped when the window closes or its checkout
  changes.
- The note says what was checked and done: "Served from this workspace on this computer only (http://127.0.0.1:52817/index.html)
  and opened in your browser. index.html matches its recorded version; the files it loads are served as they are on disk
  now." When the page differs, "Open anyway" stays, and the note says the page is served as it is on disk now.
- Any other file opens exactly as before.

Constellate runs nothing an agent wrote: the server only reads files and sends them; the page's code runs in the person's
browser.

## The served folder's limits

GET and HEAD only (405 otherwise). The request target must be a path (400 otherwise) and the `Host` must be
`127.0.0.1:<port>` or `localhost:<port>` (403 otherwise), so a page elsewhere cannot reach the server under another name.
After percent-decoding, every name in the path must be non-empty, not `.` or `..`, not start with a dot (so `.git`,
`.relate`, `.mind` and `.env` are never served), and hold no backslash, colon, control character or `* ? " < > |` (403).
Each name must then be one its folder lists, so a Windows short alias, a trailing dot or a device name is not found (404);
a listed name that is a symbolic link or a junction is refused (403). A folder is never listed (404). Content types:
`.html .htm .js .mjs .css .json .svg .png .jpg .wasm .txt .md`; anything else `application/octet-stream`, always with
`X-Content-Type-Options: nosniff` and `Cache-Control: no-store`.

Not covered: a link swapped in between the check and the read (a local race that needs write access to the checkout).

## Tests

`PageServingTests` (headless, a stand-in launcher, requests made here to 127.0.0.1): the page and a module beside it,
every content type, HEAD, refusals for `..`, encoded traversal (`%2e%2e`, `%5c`, `%2F`), absolute and drive paths, dot
folders and files, a junction leading outside, other methods, a foreign `Host`; 404 for missing names and folders; nothing
on the IPv6 loopback; the launcher's URL, the note's words, "Open anyway", a non-page file unchanged, a new server for
another checkout, and the port closed once the window closes. `RelateWriteTests` keeps the earlier Open checks for a page.
