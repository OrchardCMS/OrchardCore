import MDXComponents from '@theme-original/MDXComponents';
import TabItem from '@theme/TabItem';
import DirectiveTabs from '@site/src/components/Tabs';
import Table from '@site/src/components/Table';
import Video from '@site/src/components/Video';

export default {
  ...MDXComponents,
  // The elements of plugins/remark-tabs.mjs.
  tabs: DirectiveTabs,
  tabitem: TabItem,
  iframe: Video,
  table: Table,
};
