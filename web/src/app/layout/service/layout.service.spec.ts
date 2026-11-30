import { LayoutService } from './layout.service';

describe('LayoutService', () => {
    afterEach(() => {
        localStorage.clear();
        document.documentElement.classList.remove('app-dark');
    });

    it('recuerda el modo oscuro', () => {
        new LayoutService().toggleDarkMode();
        document.documentElement.classList.remove('app-dark');

        expect(new LayoutService().isDarkTheme()).toBe(true);
        expect(document.documentElement.classList.contains('app-dark')).toBe(true);
    });
});
