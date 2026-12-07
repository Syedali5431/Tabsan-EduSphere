// User manual content, split by chapter group.
// Chapter order: 1-7 (parts 1-2), 8-9 (part 5), 10-13 (part 3), 14-16 (part 4), 17-20 (part 6: course building, school life,
// insights, the mobile app), 21 (Troubleshooting and FAQ, the last chapter of part 4).
const part4 = require('./content-part4');
const faq = part4.filter(c => c.chapter === 'Troubleshooting and FAQ');
module.exports = [
  ...require('./content-part1'),
  ...require('./content-part2'),
  ...require('./content-part5'),
  ...require('./content-part3'),
  ...part4.filter(c => c.chapter !== 'Troubleshooting and FAQ'),
  ...require('./content-part6'),
  ...faq,
];
