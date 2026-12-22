// We add some classes to the body tag to restore the sidebar to the state it was in before reload.
// That state was saved to localStorage by adminPreferences.ts.
// We need to apply the classes BEFORE the page is rendered.
// That is why we use a MutationObserver instead of document.Ready().
import { getAdminPreferences, setCompactExplicit, AdminPreferences } from '../adminPreferences';
import { applyActionGroupStateToNode } from '../TheAdmin/actionGroup';
import { applyNavStateFromPreferences, applySelectedNavFromNavigationContext } from '../TheAdmin/sidebar';

const userPreferencesLoader = () => {
    const adminPreferences = getAdminPreferences() as AdminPreferences;
    const shouldApplyActionGroupState = !!adminPreferences?.actionGroups && Object.keys(adminPreferences.actionGroups).length > 0;

    let bodyInitialized = false;
    let actionGroupStateApplied = !shouldApplyActionGroupState;
    let selectedNavApplied = false;
    let navGroupsApplied = false;

    const tryInitializeBody = () => {
        if (bodyInitialized || !document.body) {
            return;
        }

        if (adminPreferences) {
            try {
                setCompactExplicit(adminPreferences.isCompactExplicit);
                if (adminPreferences.leftSidebarCompact) {
                    document.body.classList.add('left-sidebar-compact');
                }
                // The whole width the user picked in the top bar (contentWidth.ts), before the page is drawn.
                if (adminPreferences.contentFluid) {
                    document.body.classList.add('ta-content-fluid');
                }
            } catch (error) {
                console.error('Error while loading user preferences:', error);
            }
        }

        bodyInitialized = true;
    };

    const applyStateToNode = (node: Node) => {
        if (shouldApplyActionGroupState) {
            applyActionGroupStateToNode(node, adminPreferences);
        }
    };

    const isDone = () => {
        if (!actionGroupStateApplied && document.readyState === 'complete') {
            actionGroupStateApplied = true;
        }

        if (!navGroupsApplied) {
            navGroupsApplied = applyNavStateFromPreferences();
        }

        if (!selectedNavApplied) {
            selectedNavApplied = applySelectedNavFromNavigationContext();
        }

        return bodyInitialized && actionGroupStateApplied && navGroupsApplied && selectedNavApplied;
    };

    const tryApplyGlobalState = () => {
        tryInitializeBody();

        if (document.body) {
            applyStateToNode(document.body);
        }

        return isDone();
    };

    if (tryApplyGlobalState()) {
        return;
    }

    const observer = new MutationObserver((mutations) => {
        tryInitializeBody();

        for (const mutation of mutations) {
            for (const addedNode of mutation.addedNodes) {
                applyStateToNode(addedNode);
            }
        }

        if (isDone()) {
            observer.disconnect();
            document.removeEventListener('readystatechange', onReadyStateChange);
        }
    });

    const onReadyStateChange = () => {
        if (document.readyState !== 'complete') {
            return;
        }

        if (document.body) {
            applyStateToNode(document.body);
        }

        if (isDone()) {
            observer.disconnect();
            document.removeEventListener('readystatechange', onReadyStateChange);
        }
    };

    document.addEventListener('readystatechange', onReadyStateChange);

    observer.observe(document.documentElement, {
        childList: true,
        subtree: true,
    });
}

userPreferencesLoader();
