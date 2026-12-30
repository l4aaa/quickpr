# Reasons

Each choice names its support. **Study**: published research. **Standard**: the web accessibility guidelines. **Practice**: usability guidance or a successful product does it this way, which is weaker than a study. **Judgement**: our own taste, open to change.

## Colour

| Choice | Support | Why |
| --- | --- | --- |
| Ink bar over a light page | Practice | GitHub's published design files define a near-black header, #25292e, over a white page ([Primer Primitives](https://unpkg.com/@primer/primitives@10.7.0/dist/css/functional/themes/light.css)). Linear dimmed its navigation so that the work stands out ([Linear](https://linear.app/now/behind-the-latest-design-refresh)). |
| Colour only for what needs attention | Practice | Google's review tool shows important findings in red, running checks in yellow and the rest in grey ([Software Engineering at Google, chapter 19](https://abseil.io/resources/swe-book/html/ch19.html)). Carbon says to use plain text when nothing needs doing ([Carbon](https://www.carbondesignsystem.com/building-blocks/core/patterns/status-indicators)). |
| Blue, underlined links | Practice | Links need a visible sign that they can be clicked ([Nielsen Norman Group](https://www.nngroup.com/articles/clickable-elements/)). |
| High and Medium differ in lightness, Failed is hatched, every status has a word | Study, Standard | Colour vision differs between people ([Okabe and Ito](https://jfly.uni-koeln.de/color/), [WCAG 1.4.1](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html)). Checked with the simulation of [Machado and others](https://doi.org/10.1109/tvcg.2009.113). |
| Text at 4.5:1, controls at 3:1 | Standard | WCAG [1.4.3](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) and [1.4.11](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html). |
| Both themes, light judged first | Study | People read dark text on light more accurately ([Piepenbrock and others](https://doi.org/10.1080/00140139.2013.790485)). Dark stays because it is a common preference among developers: our judgement. |
| Green handle | Judgement | It is the logo. |

## Type

| Choice | Support | Why |
| --- | --- | --- |
| Inter with JetBrains Mono | Practice | GitLab builds its interface and code fonts on these two ([GitLab](https://design.gitlab.com/product-foundations/type-fundamentals/)). No font is fastest for everyone ([Wallace and others](https://doi.org/10.1145/3502222)), so a study cannot pick one. |
| 16px for reading, 14px at least for other text | Practice | GitHub uses 16px and 14px for body text ([Primer Primitives](https://unpkg.com/@primer/primitives@10.7.0/dist/css/functional/typography/typography.css)). A study of longer articles found larger text, up to 18 points, easier still ([Rello and others](https://www.slideshare.net/slideshow/make-it-big-the-effect-of-font-size-and-line-spacing-on-online-readability-62004998/62004998)). Our texts are one or two sentences. |
| Lines up to 68 characters | Standard | WCAG 1.4.8 sets a limit of 80 ([WCAG](https://www.w3.org/WAI/WCAG22/Understanding/visual-presentation.html)). |
| No ligatures in code | Practice | They can show characters that were not typed ([Butterick](https://practicaltypography.com/ligatures-in-programming-fonts-hell-no.html)). |
| Sentence case | Practice | [GOV.UK style guide](https://www.gov.uk/guidance/style-guide/a-to-z). |

## Pages

| Choice | Support | Why |
| --- | --- | --- |
| Few elements, familiar layout | Study | People prefer sites that look simple and familiar, and judge them within 50 milliseconds ([Tuch and others](https://research.google/blog/users-love-simple-and-familiar-designs-why-websites-need-to-make-a-great-first-impression/)). |
| Reviews as a table | Practice | Rows are easier to scan and compare than cards ([Nielsen Norman Group](https://www.nngroup.com/articles/data-tables/)). |
| Findings as cards | Practice | Cards suit items of different length that are read one at a time ([Nielsen Norman Group](https://www.nngroup.com/articles/cards-component/)). |
| Code above the message | Judgement | Review tools show comments below the line they are about. We found no study of the order inside a card. |
| Severity and category on each finding | Practice | GitHub lets people filter code alerts by severity and type ([GitHub](https://docs.github.com/en/code-security/code-scanning/managing-code-scanning-alerts/triaging-code-scanning-alerts-in-pull-requests)). |
| Three tabs with a back link | Practice | Few, short labels and unlike content suit tabs ([Nielsen Norman Group](https://www.nngroup.com/articles/tabs-used-right/)). A link to the parent page shows where you are ([breadcrumbs](https://www.nngroup.com/articles/breadcrumbs/)). |
| Bars from a zero baseline | Study | People judge position and length more accurately than angle or area ([Cleveland and McGill](https://doi.org/10.1080/01621459.1984.10478080)). |
| Strictness as three visible options, labels above | Practice | Show five or fewer options directly ([Nielsen Norman Group](https://www.nngroup.com/articles/listbox-dropdown/)). Keep labels next to their field ([forms](https://www.nngroup.com/articles/web-form-design/)). |
| Words beside icons | Practice | Few icons are understood alone ([Nielsen Norman Group](https://www.nngroup.com/articles/icon-usability/)). |
| Lens on the sign-in page | Judgement | It shows what the product does. The code around it was removed to keep the page simple. |

## Behaviour

| Choice | Support | Why |
| --- | --- | --- |
| Progress by part | Practice | Work over ten seconds needs a progress display ([Nielsen Norman Group](https://www.nngroup.com/articles/response-times-3-important-limits/)). |
| Loading, empty and failed states | Practice | [Primer on loading](https://primer.style/product/ui-patterns/loading/), [Nielsen Norman Group on empty states](https://www.nngroup.com/articles/empty-state-interface-design/). |
| "Not helpful" on every finding | Practice | Google tracks these clicks and wants under 10% false alarms ([Software Engineering at Google, chapter 20](https://abseil.io/resources/swe-book/html/ch20.html)). |
| Saying what a vote does, and that the model can be wrong | Practice | Google's People + AI Guidebook on [feedback](https://pair.withgoogle.com/chapter/feedback-controls/) and [trust](https://pair.withgoogle.com/chapter/explainability-trust/). |
| Save stays enabled | Practice | [Primer on saving](https://primer.style/product/ui-patterns/saving/). |
| Targets of 24px or more | Standard | [WCAG 2.5.8](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html). 40px and 44px buttons are our judgement. |
| Motion only while something runs | Standard | Motion can cause nausea ([WCAG 2.3.3](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html)). |

## Not proven

- Corner sizes, the 1120px page width, and the exact spacing and heading sizes are judgement. They only need to be consistent.
- No one has used this design yet. Watch three to five developers use it before treating any of this as settled.
