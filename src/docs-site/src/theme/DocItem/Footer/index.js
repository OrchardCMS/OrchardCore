import React from 'react';
import Footer from '@theme-original/DocItem/Footer';
import PageAuthors from '@site/src/components/PageAuthors';

export default function FooterWrapper(props) {
  return (
    <>
      <Footer {...props} />
      <PageAuthors />
    </>
  );
}
