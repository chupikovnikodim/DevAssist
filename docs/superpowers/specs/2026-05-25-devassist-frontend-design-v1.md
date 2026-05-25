# DevAssist Frontend — Visual Design

**Version:** v1
**Date:** 2026-05-25
**Status:** Approved (Artem T.)
**Companion doc:** `2026-05-25-devassist-frontend-architecture-v1.md`

**Scope (strict):** color, type, spacing, component visuals, layouts, appearance variants.
This file describes how things LOOK. It says nothing about when, why, or how they behave.
All dynamic copy is shown as `{placeholder}`.

**Style references:** Notion · Linear · Vercel.

---

## 1. Color tokens

| Token | Tailwind |
|---|---|
| Primary | `violet-600` |
| Primary hover | `violet-700` |
| Primary active | `violet-800` |
| Primary subtle bg | `violet-100` |
| Canvas | `white` |
| Surface | `slate-50` |
| Border | `slate-200` |
| Border focus | `violet-500` |
| Text strong | `slate-900` |
| Text body | `slate-700` |
| Text muted | `slate-500` |
| Text faint | `slate-400` |
| Success | `emerald-600` |
| Warning | `amber-500` |
| Danger text | `rose-700` |
| Danger bg | `rose-50` |
| Danger border | `rose-200` |

Theme: light only.

---

## 2. Typography

| Role | Classes |
|---|---|
| Page title | `text-2xl font-semibold text-slate-900` |
| Section heading | `text-sm font-medium text-slate-500 uppercase tracking-wide` |
| Body | `text-sm text-slate-700` |
| Body emphasized | `text-base font-medium text-slate-900` |
| Meta | `text-xs text-slate-400` |
| Code | `font-mono text-xs text-slate-800` |

Status labels render as Title Case strings.
Time fields render as relative format ("2h ago").

---

## 3. Spacing scale

- Vertical: multiples of 2 (`mt-2`, `mt-4`, `mt-6`, `mt-8`, `mt-10`)
- Page: `px-6 py-10`
- Card: `p-4`
- Form fields: `space-y-3`
- Detail page sections: `mt-8`
- List items: `space-y-2`

---

## 4. Component visual styles

### Button — primary
```html
<button class="inline-flex items-center gap-2 px-4 py-2 text-sm font-medium text-white
               bg-violet-600 hover:bg-violet-700 active:bg-violet-800
               rounded-md shadow-sm transition-colors
               focus:outline-none focus:ring-2 focus:ring-violet-500 focus:ring-offset-2
               disabled:bg-violet-300 disabled:cursor-not-allowed">
  {label}
</button>
```

### Button — ghost
```html
<button class="inline-flex items-center gap-2 px-4 py-2 text-sm font-medium text-slate-700
               bg-white hover:bg-slate-50 active:bg-slate-100
               border border-slate-300 rounded-md transition-colors
               focus:outline-none focus:ring-2 focus:ring-violet-500 focus:ring-offset-2">
  {label}
</button>
```

### Input
```html
<input class="block w-full px-3 py-2
              text-sm text-slate-900 placeholder:text-slate-400
              bg-white border border-slate-300 rounded-md shadow-sm
              transition-colors
              focus:outline-none focus:border-violet-500
              focus:ring-2 focus:ring-violet-500/20
              disabled:bg-slate-50 disabled:text-slate-500" />
```

### Textarea
Same classes as input plus `min-h-[80px]`. Code-context textarea adds `font-mono text-xs`.

### Card
```html
<a class="block p-4 bg-white hover:bg-slate-50
          border border-slate-200 rounded-lg
          transition-colors cursor-pointer">
  <div class="flex items-start justify-between gap-3">
    <h3 class="text-base font-medium text-slate-900 line-clamp-1">{title}</h3>
    {badge}
  </div>
  <p class="mt-1 text-sm text-slate-500 line-clamp-1">{description preview}</p>
  <div class="mt-2 text-xs text-slate-400">{relative time}</div>
</a>
```

### Badge
Base: `inline-flex items-center px-2 py-0.5 text-xs font-medium rounded`

| Label | Classes appended |
|---|---|
| Draft | `text-slate-700 bg-slate-100` |
| Decomposed | `text-violet-700 bg-violet-100` |
| InProgress | `text-amber-700 bg-amber-100` |
| Completed | `text-emerald-700 bg-emerald-100` |

### Subtask row
```html
<label class="flex items-start gap-3 py-2.5 px-2
              hover:bg-slate-50 rounded cursor-pointer transition-colors">
  <input type="checkbox"
         class="mt-0.5 h-4 w-4 text-violet-600 border-slate-300 rounded
                focus:ring-2 focus:ring-violet-500" />
  <span class="{titleClasses}">{subtask title}</span>
</label>
```

`{titleClasses}` variants:
- pending: `text-sm text-slate-900`
- done: `text-sm text-slate-400 line-through`

### Decompose button — appearance variants

**Default:**
```html
<button class="inline-flex items-center gap-2 px-4 py-2 text-sm font-medium text-white
               bg-violet-600 hover:bg-violet-700 active:bg-violet-800
               rounded-md shadow-sm transition-colors
               focus:outline-none focus:ring-2 focus:ring-violet-500 focus:ring-offset-2">
  <SparkleIcon class="h-4 w-4" />
  Decompose with AI
</button>
```

**Loading:**
```html
<button disabled class="inline-flex items-center gap-2 px-4 py-2 text-sm font-medium text-white
                        bg-violet-600 rounded-md shadow-sm opacity-70 cursor-not-allowed">
  <SpinnerIcon class="h-4 w-4 animate-spin" />
  Generating subtasks…
</button>
```

### Error banner
```html
<div class="mb-3 px-3 py-2 text-sm text-rose-700 bg-rose-50
            border border-rose-200 rounded">
  {error message}
</div>
```

### Empty-state card
```html
<div class="p-6 bg-slate-50 border border-slate-200 rounded-lg text-center">
  <p class="text-sm text-slate-700">{primary copy}</p>
  <p class="mt-1 text-xs text-slate-500">{secondary copy}</p>
  <div class="mt-4 flex justify-center">{primary action}</div>
</div>
```

### Header
```html
<header class="sticky top-0 z-10 bg-white border-b border-slate-200 px-6 py-3">
  <div class="max-w-3xl mx-auto text-base font-medium text-slate-900">DevAssist</div>
</header>
```

### Page container
`max-w-3xl mx-auto px-6 py-10`

---

## 5. Page layouts

### TaskListPage
```
┌───────────────────────────────────────────────────────────┐
│  DevAssist                                                │
├───────────────────────────────────────────────────────────┤
│                                                           │
│   Tasks                                  {primary CTA}    │
│                                                           │
│   {optional: inline create-task form, expanded}           │
│                                                           │
│   {card}                                                  │
│   {card}                                                  │
│   {card}                                                  │
│                                                           │
└───────────────────────────────────────────────────────────┘
```

### TaskListPage — list region variants
- **Loaded:** vertical stack of cards, `space-y-2`
- **Loading:** centered `Loading tasks…` body text
- **Empty:** centered `No tasks yet` body text
- **Faulted:** error banner spanning list width, followed by `{retry action}` (ghost button)

### TaskDetailPage
```
┌───────────────────────────────────────────────────────────┐
│  DevAssist                                                │
├───────────────────────────────────────────────────────────┤
│  ← Back to tasks                                          │
│                                                           │
│   {title}                                {badge}          │
│   Created {time} · Updated {time}                         │
│                                                           │
│   ─── DESCRIPTION ───────────────                         │
│   {description}                                           │
│                                                           │
│   ─── CODE CONTEXT ──────────────                         │
│   {code block, bg-slate-50, font-mono text-xs}            │
│                                                           │
│   ─── SUBTASKS ──────────────────                         │
│                                                           │
│   {subtasks region — variant below}                       │
│                                                           │
└───────────────────────────────────────────────────────────┘
```

### TaskDetailPage — subtasks region variants
- **Empty:** empty-state card containing primary copy, secondary copy, and Decompose button (Default variant)
- **Populated:** vertical stack of subtask rows, no card wrapper
- **Decomposing:** empty-state card with Decompose button (Loading variant)
- **Faulted:** error banner directly above the empty-state card; Decompose button reverts to Default variant inside the card

---

## 6. Interaction states

| Element | Hover | Active | Focus |
|---|---|---|---|
| Button primary | `bg-violet-700` | `bg-violet-800` | `ring-2 ring-violet-500 ring-offset-2` |
| Button ghost | `bg-slate-50` | `bg-slate-100` | `ring-2 ring-violet-500 ring-offset-2` |
| Card | `bg-slate-50` | — | inner focusable elements receive ring |
| Input / textarea | — | — | `border-violet-500 ring-2 ring-violet-500/20` |
| Subtask row label | `bg-slate-50` | — | inner checkbox receives `ring-2 ring-violet-500` |
| Checkbox | — | — | `ring-2 ring-violet-500` |

---

## 7. Visual constraints

1. One accent color only: `violet-600`. Never blue + violet.
2. Borders: 1px `slate-200`. No colored borders except focus.
3. Shadows: only `shadow-sm`.
4. Transitions: only `transition-colors`.
5. Animations: only `animate-spin` on the spinner icon.
6. Icons: inline SVG only. Allowed set: Sparkle, Spinner, Check, ChevronLeft.
7. Emoji: only the sparkle on the Decompose button.
8. Status text: Title Case.
9. Timestamps: relative format.
10. No tooltips, popovers, modals.
11. Forms expand inline within the page.

---

## 8. Visual non-goals

- Dark mode
- Skeleton loaders
- Custom fonts
- Icon library (Lucide, Heroicons, etc.)
- Component library (shadcn/ui, Radix, MUI, etc.)
- Gradients, glassmorphism, illustrations
- Drag-and-drop reordering
- Toast notification system
- Theme switcher
