import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
    selector: 'app-users',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <h1 class="text-2xl!">Usuarios</h1>
        <p class="text-muted-color">La administración de usuarios todavía no está disponible.</p>
    </div>`
})
export class Users {}
