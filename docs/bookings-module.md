# Bookings & Payments — local demo
Uses existing rentmtb schema. No seed or migration needed: use the demo customer, shop owner, receptionist and vehicles from prior modules.

Actions: QUOTE_BOOKING, CREATE_BOOKING, GET_BOOKINGS, CONFIRM_BOOKING, REJECT_BOOKING, CANCEL_BOOKING, GET_PAYMENTS, RECORD_PAYMENT, REFUND_DEPOSIT.
- Times are Vietnam local wall time (UTC+7), format yyyy-MM-dd HH:mm. Server computes ceil(duration/24h), maximum 30 days, checks approved shop and available vehicle. Vehicle row lock serializes competing booking creations; overlapping active bookings rejected. Quote is not a reservation; create recalculates.
- Customer sees own bookings; owner and receptionist see shop bookings; admin read-only. Staff can confirm/reject pending requests, customer can cancel unpaid pending/confirmed bookings. Paid cancellation, disputes and rental refunds require future workflow.
- Staff records demo rental (including delivery) and deposit separately, exact amount from booking; booking row lock prevents duplicate collection through this handler. Full deposit refund after completed return only, no adjustments or forfeitures supported. No bank calls, QR generation or actual money transfer.
- Handover transitions (delivering/renting/waiting_return/completed), contracts and real deposit reconciliation are deferred to next module. Do not manually mark production bookings completed to test. TLS and operational hardening not implemented.

Tests: build, login customer, obtain vehicle ID from Find vehicles, quote and create future interval, try same interval from another client, confirm with owner, record rental and deposit twice (second must fail), check customer history, try unauthorized access from another customer, cancel an unpaid booking. Test refund and review after handover integration. Use local demo data only.
