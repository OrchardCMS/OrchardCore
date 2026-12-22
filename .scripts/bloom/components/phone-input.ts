import type { Iti } from "intl-tel-input";

/**
 * Submits the phone number of an intl-tel-input in E.164 format, e.g. "+14155552671", and shows an icon with its status.
 * A number typed without selecting a country is submitted as is: the server validates it with the region of the current culture.
 *
 * @param input - The input rendered by the `PhoneInput` shape, with its `data-phone-*` attributes.
 * @param iti - The intl-tel-input instance of the input.
 */
export default (input: HTMLInputElement, iti: Iti) => {
    // The visible input shows the national format, so a hidden input takes its name and submits the E.164 number.
    const hiddenInput = document.createElement("input");
    hiddenInput.type = "hidden";
    hiddenInput.name = input.name;
    hiddenInput.disabled = input.disabled;
    input.removeAttribute("name");
    input.after(hiddenInput);

    const icon = document.createElement("i");
    icon.setAttribute("role", "img");
    input.closest(".phone-input")?.append(icon);

    const initialNumber = iti.getNumber();
    const { phoneVerified, verifiedText, unverifiedText, validText, invalidText } = input.dataset;

    const setIcon = (iconClass: string, text?: string) => {
        icon.className = `phone-input-icon fa-solid ${iconClass}`;
        icon.title = text ?? "";
        icon.setAttribute("aria-label", icon.title);
    };

    const update = () => {
        const number = iti.getNumber();
        hiddenInput.value = number;

        // Without a country, only the server can tell whether the number is valid.
        icon.hidden = !number || !iti.getSelectedCountryData().iso2;

        if (!iti.isValidNumberPrecise()) {
            setIcon("fa-xmark text-danger", invalidText);
        } else if (phoneVerified === "true" && number === initialNumber) {
            setIcon("fa-check-circle text-success", verifiedText);
        } else if (phoneVerified) {
            setIcon("fa-circle-exclamation", unverifiedText);
        } else {
            setIcon("fa-check text-success", validText);
        }
    };

    input.addEventListener("input", update);
    input.addEventListener("countrychange", update);
    update();
};
