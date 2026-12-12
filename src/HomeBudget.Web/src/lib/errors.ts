// Українські тексти для кодів помилок API HomeBudget.
// Для невідомих кодів показується повідомлення сервера, тож нові правила ніколи не дають порожньої помилки.
const messages: Record<string, string> = {
  "api.contract": "Сервер повернув дані в неочікуваному форматі. Оновіть сторінку; якщо не допоможе — оновіть застосунок.",
  "access.forbidden": "Недостатньо прав для цієї дії.",
  "auth.required": "Потрібно увійти в систему.",
  "validation.failed": "Деякі значення введено неправильно.",
  "budget.duplicate": "Для цієї категорії вже є ліміт — змініть його.",
  "budget.limit.invalid": "Ліміт має бути більшим за нуль.",
  "budget.month.invalid": "Неправильний місяць.",
  "budget.not_found": "Бюджет не знайдено.",
  "budget.threshold.invalid": "Поріг попередження має бути від 1 до 100 %.",
  "category.archived": "Категорію архівовано.",
  "category.color.invalid": "Колір має бути у форматі #RRGGBB.",
  "category.household.mismatch": "Категорія належить іншому домогосподарству.",
  "category.kind.mismatch": "Тип категорії не відповідає операції.",
  "category.name.invalid": "Назва категорії обов’язкова (до 64 символів).",
  "category.name.taken": "Активна категорія з такою назвою вже існує.",
  "category.not_found": "Категорію не знайдено.",
  "category.parent.archived": "Спершу відновіть батьківську категорію.",
  "category.parent.depth": "Підтримується лише один рівень підкатегорій.",
  "category.parent.invalid": "Батьківська категорія має бути того самого типу.",
  "category.parent.not_found": "Батьківську категорію не знайдено.",
  "currency.invalid": "Валюта — тризначний код ISO 4217, наприклад UAH.",
  "expense.payment_method.invalid": "Оберіть спосіб оплати.",
  "household.member.duplicate": "Користувач уже є учасником.",
  "household.member.not_found": "Користувач не є учасником домогосподарства.",
  "household.name.invalid": "Назва домогосподарства обов’язкова.",
  "household.not_found": "Домогосподарство не знайдено або доступ до нього відсутній.",
  "household.owner.required": "У домогосподарстві має залишатися хоча б один власник.",
  "household.role.invalid": "Невідома роль.",
  "money.amount.invalid": "Сума має бути більшою за нуль.",
  "money.amount.precision": "Сума може мати не більше двох знаків після коми.",
  "recurrence.end.invalid": "Дата завершення не може бути раніше за дату початку.",
  "recurrence.interval.invalid": "Інтервал має бути від 1 до 99.",
  "recurrence.start.invalid": "Дата початку не може бути давнішою за 12 місяців.",
  "recurring.category.archived": "Категорію шаблону архівовано — оберіть іншу категорію.",
  "recurring.category.mismatch": "Категорія не відповідає типу шаблону.",
  "recurring.not_found": "Шаблон не знайдено.",
  "report.period.invalid": "Початок періоду має бути не пізніше кінця.",
  "report.period.too_long": "Період звіту задовгий.",
  "transaction.date.future": "Дата не може бути в майбутньому — для планових платежів використовуйте регулярні платежі.",
  "transaction.date.invalid": "Дата занадто давня.",
  "transaction.deleted": "Транзакцію видалено.",
  "transaction.not_deleted": "Транзакцію не видалено — відновлювати нічого.",
  "transaction.not_found": "Транзакцію не знайдено.",
  "transaction.note.invalid": "Нотатка задовга.",
  "trend.period.too_long": "Період динаміки — не більше 36 місяців.",
  "user.email.invalid": "Неправильний формат e-mail.",
  "transactions.take.invalid": "За один раз можна отримати від 1 до 200 операцій.",
  "audit.take.invalid": "За один раз можна отримати від 1 до 200 записів журналу.",
  "user.email.taken": "Користувач із таким e-mail уже зареєстрований.",
  "user.name.invalid": "Вкажіть ім’я.",
  "user.not_found": "Користувача з таким e-mail не знайдено.",
};

const byStatus: Record<number, string> = {
  401: "Потрібно увійти в систему.",
  403: "Недостатньо прав для цієї дії.",
  404: "Не знайдено.",
  409: "Конфлікт із поточним станом даних.",
  500: "Помилка сервера. Спробуйте пізніше.",
};

export function messageFor(code: string, fallback?: string): string {
  const known = messages[code];
  if (known) {
    return known;
  }
  const status = /^http\.(\d+)$/.exec(code);
  if (status) {
    return byStatus[Number(status[1])] ?? fallback ?? "Не вдалося виконати запит.";
  }
  return fallback ?? "Не вдалося виконати запит.";
}
