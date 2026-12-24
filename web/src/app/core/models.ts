export interface InvoiceSummary {
  id: number;
  invoiceNo: string;
  customerName: string;
  createdAt: string;
  createdBy: string;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
}

export interface InvoiceDetail {
  invoice: InvoiceSummary;
  customerGstin: string | null;
  lines: {
    productName: string;
    qty: number;
    unitPrice: number;
    gstRate: number;
    amount: number;
    taxAmount: number;
  }[];
}
