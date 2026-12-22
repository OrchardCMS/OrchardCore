window.notificationManager = function () {

    const removeItem = (values, value) => {
        const index = values.indexOf(value);

        if (index > -1) {
            values.splice(index, 1);

            return true;
        }

        return false;
    }

    const initialize = (readUrl, unreadBadgeSelector, wrapperSelector) => {

        if (!readUrl) {
            console.log('No readUrl was provided.');

            return;
        }

        const reading = [];
        let totalUnread = 0;
        let unreadElement = null;

        if (unreadBadgeSelector) {
            unreadElement = document.querySelector(unreadBadgeSelector);

            // A capped count, such as '100+', is only a lower bound: it can't be decremented.
            if (unreadElement?.dataset.capped === 'true') {
                unreadElement = null;
            }

            if (unreadElement) {
                totalUnread = parseInt(unreadElement.innerText)
            }
        }

        var elements = document.getElementsByClassName('mark-notification-as-read');

        for (let i = 0; i < elements.length; i++) {

            ['click', 'mouseover'].forEach((evt) => {
                elements[i].addEventListener(evt, (e) => {

                    if (e.target.getAttribute('data-is-read') != "false") {
                        return;
                    }

                    var messageId = e.target.getAttribute('data-message-id');

                    if (!messageId) {
                        return;
                    }

                    if (reading.includes(messageId)) {
                        // If a message is pending request, no need to send another request.
                        return;
                    }

                    reading.push(messageId);

                    fetch(readUrl, {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json'
                        },
                        body: JSON.stringify({ messageId: messageId })
                    }).then(response => {
                        if (!response.ok) {
                            throw new Error('Failed to mark the notification as read (HTTP ' + response.status + ').');
                        }

                        return response.json();
                    })
                        .then(result => {
                            if (result.updated) {

                                if (unreadElement) {
                                    if (totalUnread > 1) {
                                        unreadElement.innerText = --totalUnread;
                                    } else {
                                        unreadElement.style.display = 'none';
                                    }
                                }

                                if (wrapperSelector) {
                                    var wrapper = e.target.closest(wrapperSelector);
                                    if (wrapper) {
                                        wrapper.classList.remove('notification-is-unread');
                                        wrapper.classList.add('notification-is-read');
                                        wrapper.setAttribute('data-is-read', true);
                                        removeItem(reading, messageId);
                                    }
                                } else {
                                    e.target.classList.remove('notification-is-unread');
                                    e.target.classList.add('notification-is-read');
                                    e.target.setAttribute('data-is-read', true);
                                    removeItem(reading, messageId);
                                }
                            }

                            var targetUrl = e.target.getAttribute('data-target-url');

                            if (targetUrl) {
                                var url = new URL(targetUrl, document.baseURI);

                                // Other schemes, such as 'javascript:', would run a script in the page.
                                if (url.protocol === 'http:' || url.protocol === 'https:') {
                                    window.location.assign(url.href);
                                }
                            }
                        })
                        .catch(error => {
                            // Allow the message to be marked as read again on the next click.
                            removeItem(reading, messageId);
                            console.error(error);
                        });
                });
            });
        }
    }

    return {
        initializeContainer: initialize
    };
}();
