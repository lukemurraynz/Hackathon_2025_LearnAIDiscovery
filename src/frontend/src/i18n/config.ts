import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';

// Import translation files
const resources = {
  en: {
    translation: {
      welcome: "Welcome to Microsoft Learn AI Discovery",
      search: "Search Content",
      accessibility: "Accessibility Check",
      journey: "Learning Journey"
    }
  },
  es: {
    translation: {
      welcome: "Bienvenido a Microsoft Learn AI Discovery",
      search: "Buscar Contenido",
      accessibility: "Verificación de Accesibilidad",
      journey: "Trayectoria de Aprendizaje"
    }
  }
};

i18n
  .use(initReactI18next)
  .init({
    resources,
    lng: 'en',
    fallbackLng: 'en',
    interpolation: {
      escapeValue: false
    }
  });

export default i18n;