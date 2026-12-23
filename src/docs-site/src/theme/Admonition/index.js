import React from 'react';
import {processAdmonitionProps} from '@docusaurus/theme-common';
import Admonition from '@theme-original/Admonition';

/** Gives a note without a title, such as `:::note`, its kind as a title: "Note", where the theme writes "note". */
export default function AdmonitionWrapper(unprocessedProps) {
  const props = processAdmonitionProps(unprocessedProps);

  return <Admonition {...props} title={props.title ?? `${props.type.charAt(0).toUpperCase()}${props.type.slice(1)}`} />;
}
