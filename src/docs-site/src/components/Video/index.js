import React from 'react';
import styles from './styles.module.css';

/**
 * The embed code of a video, as YouTube gives it: the player takes the width of the page, and is only loaded when the
 * reader scrolls to it.
 */
export default function Video({width, height, frameBorder, title = 'Video', ...props}) {
  return (
    <div className={styles.video}>
      <iframe {...props} title={title} loading="lazy" allowFullScreen />
    </div>
  );
}
