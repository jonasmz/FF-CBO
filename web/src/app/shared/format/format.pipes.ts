import { Pipe, PipeTransform, inject } from '@angular/core';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatDateTime, formatLocalDate, formatMoney, formatQuantity } from './format';

// Son puros: los ajustes deben estar cargados antes de mostrar la pantalla.

@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
    private readonly settings = inject(AppSettings);

    transform(value: number | null | undefined): string {
        return formatMoney(value, this.settings.currency());
    }
}

@Pipe({ name: 'quantity' })
export class QuantityPipe implements PipeTransform {
    transform(value: number | null | undefined, maxDecimals = 3): string {
        return formatQuantity(value, maxDecimals);
    }
}

@Pipe({ name: 'dateTime' })
export class DateTimePipe implements PipeTransform {
    private readonly settings = inject(AppSettings);

    transform(value: string | null | undefined): string {
        return formatDateTime(value, this.settings.timeZone());
    }
}

@Pipe({ name: 'localDate' })
export class LocalDatePipe implements PipeTransform {
    transform(value: string | null | undefined): string {
        return formatLocalDate(value);
    }
}
