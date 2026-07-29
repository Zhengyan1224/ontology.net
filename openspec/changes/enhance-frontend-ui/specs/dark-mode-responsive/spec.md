## ADDED Requirements

### Requirement: Dark mode toggle
The application SHALL support a light and dark theme toggle, persisted to `localStorage`.

#### Scenario: Toggle dark mode
- **WHEN** user clicks the theme toggle button (🌙/☀️)
- **THEN** the page theme switches between light and dark modes, and the preference is saved to `localStorage`

#### Scenario: Persisted across reloads
- **WHEN** user reloads the page after setting dark mode
- **THEN** the dark mode is applied before rendering (no flash of light content)

#### Scenario: CSS custom property theming
- **WHEN** dark mode is active
- **THEN** all colors are controlled by `[data-theme="dark"]` CSS custom properties, covering backgrounds, text, borders, cards, nav, tables, and modals

### Requirement: Responsive layout
The application SHALL adapt to viewport widths from 320 px to desktop (1400 px+).

#### Scenario: Tablet layout (768–1024 px)
- **WHEN** viewport width is between 768 and 1024 px
- **THEN** the grid layout switches from 2-column to single-column, the nav wraps, and card padding reduces

#### Scenario: Mobile layout (320–767 px)
- **WHEN** viewport width is below 768 px
- **THEN** the nav becomes a hamburger menu, tables are scrollable horizontally, modals become full-screen, and font sizes are adjusted for touch targets (min 44 px)
