# Components

How and when to use each part. See them in [preview.html](preview.html); the styles are in [components.css](components.css).

## Navigation

### AppBar

The ink bar at the top of every signed-in page.

Shows the lens mark, the name, the signed-in user and Sign out. It holds no page navigation. Provide the login. Use `app-bar` as the ground, so that it stays visible in the dark theme.

### RepositoryTabs

Moves between a repository's reviews, statistics and settings.

Place it under the page title on all three pages. Mark the open page with `aria-current="page"`. These are links to pages, so use `nav` and `a`, never `role="tab"`. It replaces the loose text links at the top of each page.

## Actions

### Button

Starts an action. Use a link to go to another page.

At most one `primary` button per page. Everything else is the default bordered button. Votes are toggles: set `aria-pressed`. The label is a verb and stays the same through the flow: Save, Saving…, "Settings saved". Keep Save enabled when the form is unchanged or not valid, and explain on click. Disable it only while the request runs.

## Reviews

### Finding

One possible problem, with the line of code it is about.

The line of code is the largest block, because it is the evidence. Order inside the card: severity and file, code, message, suggestion, votes. Sort findings by severity, high first. The reason field appears after a vote, with a visible label. A line below says that the vote is saved and what it does, or that saving failed. Vote buttons are never disabled, so that keyboard focus stays in place. Links and buttons are at least 24px high, 44px for buttons on a phone.

### LiveReview

Shows the review that is running now, one segment per part.

Place it above the review list and remove it when the review ends. Provide the parts done and the total. Before the total is known, leave out the segments. The strip counts seconds, so it is not a live region: a visually hidden `role="status"` line announces each change of the review instead.

### ReviewList

Lists the reviews of a repository, newest first.

The pull request title leads, with its number and commit below. The findings count links to the findings. On a phone the duration and time columns disappear and each row becomes two lines.

### SeverityLabel

Ranks a finding with a three-step meter, a word and its category.

The meter carries the rank without colour. Never use it for a review's status, and never show the colour without the word. It says how bad the problem would be, not how sure the model is.

### StatusLabel

Says where a review is, with an icon and a word.

Only running and failed reviews have colour. Queued, completed and skipped stay `ink-muted`, because they need nothing from the reader. Add the reason after a colon: "Skipped: draft". A failed review also says what to do next.

## Statistics

### CategoryTable

Counts findings by category and severity.

The bar compares the totals, relative to the largest category. Zeros are muted.

### StatFigure

A key number with its label above it.

Two or three in a row, directly on the ground without boxes. Show an en dash when there is no value yet, never 0%.

### WeekChart

Columns per week over the last 12 weeks.

Failed is hatched as well as orange, because grey and orange have nearly the same lightness. One series uses `chart-completed` and needs no legend. A week without data leaves a gap. Each column can be focused and shows the same details as on hover. Keep the table of weekly numbers below it.

## Forms

### Field

A label, a control and one line of help.

Labels sit above the control. Help sits below it and says what happens, including limits. Strictness shows its three options at once instead of hiding them in a menu.

## Repositories

### RepositoryList

Lists the repositories of one account.

The name leads to the reviews. A repository that was just added gets `accent-tint` and the words "Just added". A lock with a title marks private ones.

## Messages

### EmptyState

Says what is missing and what to do next.

An empty page has a heading, one sentence and at most one button. An error says what happened and how to continue, on `danger-tint` with an icon. Offer Try again only when trying again can help. Keep what the person typed.

### LoadingState

Holds the place of a list while it loads.

Show it only when loading takes longer than a second, so that it does not flash. Name what is loading. Use the shape of the rows that follow, so that nothing jumps. Never show an empty state before the answer is in.

## Screens

### FindingsScreen

The findings of one review.

Keep the sentence that says the model can be wrong.

### PhoneFindings

The findings page on a phone.

Long lines of code scroll inside their own block.

### PhoneReviews

The reviews page on a phone.

Rows become two lines and controls grow to 44px.

### RepositoriesScreen

The start page after signing in.

One panel per account.

### ReviewsScreen

A repository's reviews, updating live.

The running review sits above the list.

### SettingsScreen

A repository's settings.

One panel, at most 760px wide, with Save at the end.

### SignInScreen

The sign-in page, the one place the brand fills the screen.

Use the lens picture only here. In the app it fills the height of the window.

### StatisticsScreen

How reviews and feedback develop over 12 weeks.

Figures first, then the charts, then the table.
