# Contributing

Thank you for helping! Problem reports, pictures, routes and code are all welcome.

## Share your log
Logs of finished runs help a lot, **also when everything was perfect**. How: [Sharing your log](../docs/troubleshooting.md#sharing-your-log).

## Report a problem
Open an issue with the **Problem report** template. Please add:
- `oot26_logs/log.txt` (or `log_previous.txt` if you loaded the script again after the run),
- a picture of `oot26_logs/_current.png` (script setting "Save preview image"),
- your Run Category, your split names and the game language.

Look at the files before you share them: everything in an issue is public.

## Pictures and routes
- New reference pictures: say which moment they show, from which game language, and that they come from your own
  recording (or that the runner allowed it). Pictures with text (area names, menus) go into the language folder,
  for example `oot26_images/fr/`.
- New routes: link the route document you used and your split names. From version 2.10 a route of a category is
  its own rule file, `oot26_images/categories/<category>--<route>.txt`.

## Code
1. Fork the repository and make a branch from `main`.
2. Keep changes small and focused, one topic per pull request.
3. Write in English (code, comments, docs). Do not add file paths, names or other private data to logs.
4. Do not remove splits, detection methods or pictures without asking first in an issue.
5. Describe in the pull request what you changed, why, and how you tested it (a run, a recording, the log).

`main` only changes through pull requests. The maintainer decides what is merged and when a version is released.

## License
By contributing you agree that your code and text are released under the [GPL-3.0](../LICENSE) like the rest of the
project. Pictures are not covered by that license; see the Credits in the [README](../README.md#credits).
