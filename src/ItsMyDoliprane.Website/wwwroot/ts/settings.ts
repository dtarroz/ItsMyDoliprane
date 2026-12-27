import { ApiDrug } from './api/_drug.js';
import { ApiPerson } from './api/_person.js';

const $rows = document.querySelectorAll<HTMLElement>('.settings-row');

$rows.forEach(row => {
    const drugId = parseInt(row.dataset['drugId'] ?? '', 10);
    const $checkboxes = row.querySelectorAll<HTMLInputElement>('input[type="checkbox"]');

    $checkboxes.forEach($checkbox => {
        $checkbox.addEventListener('change', () => {
            const forAdult = (row.querySelector<HTMLInputElement>('input[data-field="forAdult"]')?.checked) ?? false;
            const forChild = (row.querySelector<HTMLInputElement>('input[data-field="forChild"]')?.checked) ?? false;
            const forBaby = (row.querySelector<HTMLInputElement>('input[data-field="forBaby"]')?.checked) ?? false;

            ApiDrug.update({ id: drugId, forAdult, forChild, forBaby })
                .catch((_error: string) => {
                    $checkbox.checked = !$checkbox.checked;
                    alert("Erreur lors de la sauvegarde, veuillez réessayer.");
                });
        });
    });
});

const $personRows = document.querySelectorAll<HTMLElement>('.settings-row-person');

$personRows.forEach(row => {
    const personId = parseInt(row.dataset['personId'] ?? '', 10);
    const $select = row.querySelector<HTMLSelectElement>('select[data-field="personType"]');

    $select?.addEventListener('change', () => {
        const value = $select.value;
        let isAdult = false;
        let isBebe = false;
        if (value === 'adulte') {
            isAdult = true;
            isBebe = false;
        }
        else if (value === 'bebe') {
            isAdult = false;
            isBebe = true;
        }

        ApiPerson.update({ id: personId, isAdult, isBebe })
            .catch((_error: string) => {
                alert("Erreur lors de la sauvegarde, veuillez réessayer.");
            });
    });
});
