/** The search contexts of docusaurus.config.js. */
const USER_MANUAL = 'en/latest/user-manual';
const TECHNICAL_MANUAL = 'en/latest';

/** Both manuals, the default. */
export const BOTH_MANUALS = {user: true, technical: true};

/** Gets the search context of a choice of manuals: both search everything (the empty context), one searches only it. */
export function searchContextOf({user, technical}) {
  if (user && technical) {
    return '';
  }

  return user ? USER_MANUAL : TECHNICAL_MANUAL;
}

/** Gets the manuals a search context searches, such as the `ctx` parameter of the search page. */
export function scopeOf(context) {
  if (context === USER_MANUAL) {
    return {user: true, technical: false};
  }

  return context === TECHNICAL_MANUAL ? {user: false, technical: true} : BOTH_MANUALS;
}

/** Ticks or clears one manual. At least one stays ticked: clearing the only ticked one changes nothing. */
export function toggleManual(scope, manual, checked) {
  const next = {...scope, [manual]: checked};

  return next.user || next.technical ? next : scope;
}
