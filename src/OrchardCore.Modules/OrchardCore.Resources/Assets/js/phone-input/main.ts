import intlTelInput from "intl-tel-input/intlTelInputWithUtils";
import observeAndInit from "@orchardcore/bloom/helpers/observeAndInit";
import phoneInput from "@orchardcore/bloom/components/phone-input";
import "intl-tel-input/build/css/intlTelInput.css";
import "./phone-input.css";

observeAndInit("[data-phone-input]", (element) => {
    const input = element as HTMLInputElement;

    const iti = intlTelInput(input, {
        separateDialCode: true,
        // Accept every type of number, as the server does. Only mobile numbers are valid by default.
        validationNumberTypes: null,
    });

    phoneInput(input, iti);
});
