// The DisplayDriver prefixes generated ids (SiteDisplayDriver/SectionDisplayDriverBase's
// default prefix includes the settings class name), so hardcoded getElementById(...) never
// matches - use attribute selectors against each field-name suffix instead.
const deliveryMethod = document.querySelector<HTMLSelectElement>("select[id$='DeliveryMethod']");
const autoSelectEncryption = document.querySelector<HTMLInputElement>("input[id$='AutoSelectEncryption']");
const encryptionMethod = document.querySelector<HTMLSelectElement>("select[id$='EncryptionMethod']");

// The options of each delivery method are in a card of their own, the fieldset with a legend holding them.
const getContainer = (section: HTMLElement) => {
    const card = section.closest<HTMLElement>("fieldset");

    return card?.querySelector(":scope > legend") ? card : section;
};

const showSelectedDeliveryMethod = () => {
    document.querySelectorAll<HTMLElement>("[data-smtp-delivery-method]").forEach((section) => {
        getContainer(section).classList.toggle("d-none", section.dataset.smtpDeliveryMethod !== deliveryMethod?.value);
    });
};

const showEncryptionMethod = () => {
    if (encryptionMethod && autoSelectEncryption) {
        encryptionMethod.disabled = autoSelectEncryption.checked;
    }
};

deliveryMethod?.addEventListener("change", showSelectedDeliveryMethod);
showSelectedDeliveryMethod();

autoSelectEncryption?.addEventListener("change", showEncryptionMethod);
showEncryptionMethod();

export {};
