import React, {useEffect, useRef, useState} from 'react';
import styles from './styles.module.css';

/** A table that is wider than the page scrolls, so it takes the focus: the arrow keys then scroll it. */
export default function Table(props) {
  const ref = useRef(null);
  const [scrolls, setScrolls] = useState(false);

  useEffect(() => {
    const element = ref.current;
    const observer = new ResizeObserver(() => setScrolls(element.scrollWidth > element.clientWidth + 1));
    observer.observe(element);
    observer.observe(element.firstElementChild);

    return () => observer.disconnect();
  }, []);

  return (
    <div ref={ref} className={`oc-table ${styles.table}`} {...(scrolls && {tabIndex: 0, role: 'group', 'aria-label': 'Table, scrolls sideways'})}>
      <table {...props} />
    </div>
  );
}
