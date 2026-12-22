import {themes} from 'prism-react-renderer';

/**
 * The colors of code blocks: GitHub's in light mode and One Dark's in dark mode, with the colors that are too faint to
 * read changed, so every token has a contrast of at least 4.5:1 (WCAG 2.2 AA), also on a highlighted line.
 */
const LIGHT = {
  '#999988': '#59594d',
  '#e3116c': '#ab0a4f',
  '#36acaa': '#0a6664',
  '#00a4db': '#005a83',
  '#d73a49': '#a81e2d',
};

const DARK = {
  'hsl(220, 10%, 40%)': '#b3bac5',
  'hsl(29, 54%, 61%)': '#e5b98c',
  'hsl(286, 60%, 67%)': '#dcaaee',
  'hsl(355, 65%, 65%)': '#f4a3aa',
  'hsl(95, 38%, 62%)': '#a9d08c',
  'hsl(207, 82%, 66%)': '#8ccaf7',
  'hsl(187, 47%, 55%)': '#7fd0da',
};

const withColors = (theme, colors) => ({
  ...theme,
  styles: theme.styles.map(({types, style: {opacity, ...style}}) => ({
    types,
    style: style.color ? {...style, color: colors[style.color] ?? style.color} : style,
  })),
});

export const light = withColors(themes.github, LIGHT);
export const dark = withColors(themes.oneDark, DARK);
