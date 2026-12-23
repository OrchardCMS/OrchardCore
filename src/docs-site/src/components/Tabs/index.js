import React, {Children, isValidElement} from 'react';
import Tabs from '@theme/Tabs';

/** The tabs of a `:::tabs` directive, see plugins/remark-tabs.mjs. */
export default function DirectiveTabs({children, 'data-group': group}) {
  return <Tabs groupId={group}>{Children.toArray(children).filter(isValidElement)}</Tabs>;
}
