import { LayoutService } from './layout.service';

describe('LayoutService', () => {
    afterEach(() => {
        localStorage.clear();
        document.documentElement.classList.remove('app-dark');
    });

    it('recuerda la apariencia elegida', () => {
        const service = new LayoutService();
        service.toggleDarkMode();
        service.setPrimary('blue');
        document.documentElement.classList.remove('app-dark');

        expect(new LayoutService().layoutConfig()).toMatchObject({ darkTheme: true, primary: 'blue' });
        expect(document.documentElement.classList.contains('app-dark')).toBe(true);
    });
});
