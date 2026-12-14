import { transactionsApi, type TransactionFilter } from "../api/endpoints";
import type { Transaction } from "../api/types";
import { kindLabels, paymentLabels } from "./format";

// Формат для Excel з українською локаллю: роздільник «;», десяткова кома, UTF-8 з BOM, щоб кирилиця не ламалась.
const delimiter = ";";
const byteOrderMark = "﻿";

/** Найбільша сторінка, яку віддає API; експорт проходить усі сторінки фільтра. */
const exportPageSize = 200;

/**
 * Клітинка CSV. Значення, що починаються з =, +, -, @ або табуляції, табличний редактор виконав би як формулу
 * (CSV injection): контрагента й нотатку вводять користувачі, тож такі значення починаємо з апострофа.
 */
export function csvCell(value: string): string {
  const safe = /^[=+\-@\t\r]/.test(value) ? `'${value}` : value;
  return /[";\r\n]/.test(safe) ? `"${safe.replaceAll('"', '""')}"` : safe;
}

export function toCsv(rows: readonly (readonly string[])[]): string {
  return byteOrderMark + rows.map((row) => row.map(csvCell).join(delimiter)).join("\r\n") + "\r\n";
}

function csvAmount(amount: number): string {
  return amount.toFixed(2).replace(".", ",");
}

export function transactionsCsv(transactions: readonly Transaction[]): string {
  const header = ["Дата", "Тип", "Категорія", "Сума", "Валюта", "Контрагент", "Нотатка", "Спосіб оплати", "Вніс", "Регулярний платіж", "Видалено"];
  const rows = transactions.map((t) => [
    t.occurredOn,
    kindLabels[t.kind],
    t.categoryName,
    csvAmount(t.amount),
    t.currency,
    t.counterparty ?? "",
    t.note ?? "",
    t.paymentMethod ? paymentLabels[t.paymentMethod] : "",
    t.recordedByName,
    t.recurringTransactionId ? "так" : "",
    t.isDeleted ? "так" : "",
  ]);
  return toCsv([header, ...rows]);
}

/**
 * Усі операції за фільтром, а не лише завантажені на сторінці. Наступна сторінка залежить від курсора попередньої,
 * тож сторінки запитуються по черзі.
 */
export async function fetchAllTransactions(householdId: string, filter: TransactionFilter, cursor?: string): Promise<Transaction[]> {
  const page = await transactionsApi.list(householdId, { ...filter, take: exportPageSize, cursor });
  return page.nextCursor ? [...page.items, ...(await fetchAllTransactions(householdId, filter, page.nextCursor))] : page.items;
}

export function downloadText(fileName: string, text: string, type = "text/csv;charset=utf-8"): void {
  const url = URL.createObjectURL(new Blob([text], { type }));
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
